using GenoCare.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<FileOutboxStore>();
builder.Services.AddSingleton<SqliteOutboxStore>();
builder.Services.AddSingleton<FileAuditStore>();
builder.Services.AddSingleton<SqliteAuditStore>();
builder.Services.AddSingleton<FilePickTaskStore>();
builder.Services.AddSingleton<SqlitePickTaskStore>();
builder.Services.AddSingleton<FileCatalogStore>();
builder.Services.AddSingleton<SqliteCatalogStore>();
var app = builder.Build();
var apiKey = Environment.GetEnvironmentVariable("GENOCARE_API_KEY") ?? "dev-only-key";
if (app.Environment.IsProduction() && apiKey == "dev-only-key")
    throw new InvalidOperationException("GENOCARE_API_KEY must be configured in Production.");

app.MapGet("/api/v1/health", () => Results.Ok(new
{
    status = "ok",
    service = "genocare-api",
    version = "v1"
}));

app.MapGet("/api/v1/capabilities", () => Results.Ok(new
{
    version = "v1",
    readOnly = false,
    sourceOfTruthConfigured = true,
    authenticationConfigured = true,
    synchronizationConfigured = true,
    storageMode = "temporary-file",
    productionReady = false
}));

app.MapGet("/api/v1/products", async (HttpRequest request, FileCatalogStore catalog, SqliteCatalogStore centralCatalog, CancellationToken cancellationToken) =>
{
    if (!request.Headers.TryGetValue("X-Api-Key", out var suppliedKey) || suppliedKey != apiKey)
        return Results.Unauthorized();
    var products = Environment.GetEnvironmentVariable("GENOCARE_API_SQLITE") is null
        ? await catalog.ListAsync(cancellationToken)
        : await centralCatalog.ListAsync(cancellationToken);
    var query = request.Query["q"].ToString();
    if (!string.IsNullOrWhiteSpace(query))
        products = products.Where(product => product.ProductId.Contains(query, StringComparison.OrdinalIgnoreCase) || product.Code.Contains(query, StringComparison.OrdinalIgnoreCase) || product.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
    return Results.Ok(products);
});

app.MapGet("/api/v1/sync/policy", () => Results.Ok(new
{
    sourceOfTruth = "central-api",
    identity = "temporary-api-key",
    conflict = "server-wins",
    retry = "client-operation-id",
    offlineWrites = "queued-until-confirmed"
}));

app.MapPost("/api/v1/drafts", async (HttpRequest request, DraftInvoice draft, FileOutboxStore outbox, SqliteOutboxStore centralOutbox, FileAuditStore audit, SqliteAuditStore centralAudit, CancellationToken cancellationToken) =>
{
    if (!request.Headers.TryGetValue("X-Api-Key", out var suppliedKey) || suppliedKey != apiKey)
        return Results.Unauthorized();
    if (!request.Headers.TryGetValue("X-Client-Operation-Id", out var operationId) || string.IsNullOrWhiteSpace(operationId))
        return Results.BadRequest(new { error = "X-Client-Operation-Id is required." });
    var payload = System.Text.Json.JsonSerializer.Serialize(draft);
    var clientOperationId = operationId.ToString();
    var stored = Environment.GetEnvironmentVariable("GENOCARE_API_SQLITE") is null
        ? await outbox.PutIfAbsentAsync(clientOperationId, "invoice-draft", payload, cancellationToken)
        : await centralOutbox.PutIfAbsentAsync(clientOperationId, "invoice-draft", payload, cancellationToken);
    var auditEvent = new AuditEvent(Guid.NewGuid().ToString("N"), "draft.upsert", clientOperationId, "temporary-api-key", DateTimeOffset.UtcNow, stored.Status);
    if (Environment.GetEnvironmentVariable("GENOCARE_API_SQLITE") is null) await audit.AppendAsync(auditEvent, cancellationToken);
    else await centralAudit.AppendAsync(auditEvent, cancellationToken);
    var canonicalDraft = System.Text.Json.JsonSerializer.Deserialize<DraftInvoice>(stored.Payload) ?? draft;
    return Results.Ok(new { operationId = stored.ClientOperationId, draft = canonicalDraft, status = stored.Status });
});

app.MapGet("/api/v1/audit", async (FileAuditStore audit, CancellationToken cancellationToken) => Results.Ok(await audit.ListAsync(cancellationToken)));

app.MapPost("/api/v1/pick-tasks", async (HttpRequest request, PickTask task, FilePickTaskStore tasks, SqlitePickTaskStore centralTasks, FileAuditStore audit, CancellationToken cancellationToken) =>
{
    if (!request.Headers.TryGetValue("X-Api-Key", out var suppliedKey) || suppliedKey != apiKey)
        return Results.Unauthorized();
    if (string.IsNullOrWhiteSpace(task.TaskId) || string.IsNullOrWhiteSpace(task.DraftOperationId) || task.Lines.Count == 0)
        return Results.BadRequest(new { error = "TaskId, DraftOperationId and at least one line are required." });
    if (task.Lines.Any(line => line.RequestedQuantity <= 0 || line.PickedQuantity < 0 || line.PickedQuantity > line.RequestedQuantity))
        return Results.BadRequest(new { error = "Picked quantity must be between zero and requested quantity." });
    var normalized = task with { Status = "Pending" };
    var stored = Environment.GetEnvironmentVariable("GENOCARE_API_SQLITE") is null
        ? await tasks.PutIfAbsentAsync(normalized, cancellationToken)
        : await centralTasks.PutIfAbsentAsync(normalized, cancellationToken);
    await audit.AppendAsync(new AuditEvent(Guid.NewGuid().ToString("N"), "pick-task.create", task.TaskId, "temporary-api-key", DateTimeOffset.UtcNow, stored.Status), cancellationToken);
    return Results.Ok(stored);
});

app.MapGet("/api/v1/pick-tasks/{taskId}", async (string taskId, FilePickTaskStore tasks, CancellationToken cancellationToken) =>
{
    var task = await tasks.GetAsync(taskId, cancellationToken);
    return task is null ? Results.NotFound() : Results.Ok(task);
});

app.MapGet("/api/v1/pick-tasks", async (HttpRequest request, FilePickTaskStore tasks, CancellationToken cancellationToken) =>
{
    if (!request.Headers.TryGetValue("X-Api-Key", out var suppliedKey) || suppliedKey != apiKey)
        return Results.Unauthorized();
    return Results.Ok(await tasks.ListAsync(cancellationToken));
});

app.MapPost("/api/v1/pick-tasks/{taskId}/scans", async (HttpRequest request, string taskId, PickScanEvent scan, FilePickTaskStore tasks, FileOutboxStore outbox, FileAuditStore audit, CancellationToken cancellationToken) =>
{
    if (!request.Headers.TryGetValue("X-Api-Key", out var suppliedKey) || suppliedKey != apiKey)
        return Results.Unauthorized();
    if (!request.Headers.TryGetValue("X-Client-Operation-Id", out var operationId) || string.IsNullOrWhiteSpace(operationId))
        return Results.BadRequest(new { error = "X-Client-Operation-Id is required." });
    if (scan.Quantity <= 0 || string.IsNullOrWhiteSpace(scan.ProductId))
        return Results.BadRequest(new { error = "ProductId and positive quantity are required." });
    var clientOperationId = operationId.ToString();
    if (await outbox.GetAsync(clientOperationId, cancellationToken) is not null)
    {
        var existingTask = await tasks.GetAsync(taskId, cancellationToken);
        return existingTask is null ? Results.NotFound() : Results.Ok(existingTask);
    }
    try
    {
        await outbox.PutIfAbsentAsync(clientOperationId, "pick-scan", System.Text.Json.JsonSerializer.Serialize(scan), cancellationToken);
        var updated = await tasks.ApplyScanAsync(taskId, scan, cancellationToken);
        if (updated is null) return Results.NotFound();
        await audit.AppendAsync(new AuditEvent(Guid.NewGuid().ToString("N"), "pick-task.scan", clientOperationId, "temporary-api-key", DateTimeOffset.UtcNow, updated.Status), cancellationToken);
        return Results.Ok(updated);
    }
    catch (InvalidOperationException exception) { return Results.BadRequest(new { error = exception.Message }); }
});

app.MapGet("/api/v1/outbox/{clientOperationId}", async (string clientOperationId, FileOutboxStore outbox, CancellationToken cancellationToken) =>
{
    var operation = await outbox.GetAsync(clientOperationId, cancellationToken);
    return operation is null ? Results.NotFound() : Results.Ok(operation);
});

app.Run();

public partial class Program;


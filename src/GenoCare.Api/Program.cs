using GenoCare.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<FileOutboxStore>();
builder.Services.AddSingleton<FileAuditStore>();
var app = builder.Build();
var apiKey = Environment.GetEnvironmentVariable("GENOCARE_API_KEY") ?? "dev-only-key";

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
    synchronizationConfigured = true
}));

app.MapGet("/api/v1/sync/policy", () => Results.Ok(new
{
    sourceOfTruth = "central-api",
    identity = "temporary-api-key",
    conflict = "server-wins",
    retry = "client-operation-id",
    offlineWrites = "queued-until-confirmed"
}));

app.MapPost("/api/v1/drafts", async (HttpRequest request, DraftInvoice draft, FileOutboxStore outbox, FileAuditStore audit, CancellationToken cancellationToken) =>
{
    if (!request.Headers.TryGetValue("X-Api-Key", out var suppliedKey) || suppliedKey != apiKey)
        return Results.Unauthorized();
    if (!request.Headers.TryGetValue("X-Client-Operation-Id", out var operationId) || string.IsNullOrWhiteSpace(operationId))
        return Results.BadRequest(new { error = "X-Client-Operation-Id is required." });
    var payload = System.Text.Json.JsonSerializer.Serialize(draft);
    var clientOperationId = operationId.ToString();
    var stored = await outbox.PutIfAbsentAsync(clientOperationId, "invoice-draft", payload, cancellationToken);
    await audit.AppendAsync(new AuditEvent(Guid.NewGuid().ToString("N"), "draft.upsert", clientOperationId, "temporary-api-key", DateTimeOffset.UtcNow, stored.Status), cancellationToken);
    var canonicalDraft = System.Text.Json.JsonSerializer.Deserialize<DraftInvoice>(stored.Payload) ?? draft;
    return Results.Ok(new { operationId = stored.ClientOperationId, draft = canonicalDraft, status = stored.Status });
});

app.MapGet("/api/v1/audit", async (FileAuditStore audit, CancellationToken cancellationToken) => Results.Ok(await audit.ListAsync(cancellationToken)));

app.MapGet("/api/v1/outbox/{clientOperationId}", async (string clientOperationId, FileOutboxStore outbox, CancellationToken cancellationToken) =>
{
    var operation = await outbox.GetAsync(clientOperationId, cancellationToken);
    return operation is null ? Results.NotFound() : Results.Ok(operation);
});

app.Run();

public partial class Program;


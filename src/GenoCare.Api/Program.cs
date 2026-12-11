var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var drafts = new System.Collections.Concurrent.ConcurrentDictionary<string, object>();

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

app.MapPost("/api/v1/drafts", (HttpRequest request, DraftInvoice draft) =>
{
    if (!request.Headers.TryGetValue("X-Client-Operation-Id", out var operationId) || string.IsNullOrWhiteSpace(operationId))
        return Results.BadRequest(new { error = "X-Client-Operation-Id is required." });
    var stored = drafts.GetOrAdd(operationId.ToString(), _ => new { operationId = operationId.ToString(), draft, status = "accepted" });
    return Results.Ok(stored);
});

app.Run();

public partial class Program;

public sealed record DraftInvoice(string CustomerId, IReadOnlyList<DraftLine> Lines);
public sealed record DraftLine(string ProductId, int Quantity);

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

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

app.Run();

public partial class Program;

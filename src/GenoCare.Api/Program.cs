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
    readOnly = true,
    sourceOfTruthConfigured = false,
    authenticationConfigured = false,
    synchronizationConfigured = false
}));

app.Run();

public partial class Program;

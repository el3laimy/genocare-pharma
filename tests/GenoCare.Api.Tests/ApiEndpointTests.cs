using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace GenoCare.Api.Tests;

public sealed class ApiEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiEndpointTests(WebApplicationFactory<Program> factory) => _client = factory.CreateClient();

    [Fact]
    public async Task HealthEndpointReturnsVersionedOkResponse()
    {
        var response = await _client.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(body);
        Assert.Equal("ok", body!.Status);
        Assert.Equal("v1", body.Version);
    }

    [Fact]
    public async Task CapabilitiesEndpointDeclaresReadOnlyUnconfiguredService()
    {
        var body = await _client.GetFromJsonAsync<CapabilitiesResponse>("/api/v1/capabilities");
        Assert.NotNull(body);
        Assert.True(body!.ReadOnly);
        Assert.False(body.SourceOfTruthConfigured);
        Assert.False(body.AuthenticationConfigured);
        Assert.False(body.SynchronizationConfigured);
    }

    private sealed record HealthResponse(string Status, string Service, string Version);
    private sealed record CapabilitiesResponse(string Version, bool ReadOnly, bool SourceOfTruthConfigured, bool AuthenticationConfigured, bool SynchronizationConfigured);
}

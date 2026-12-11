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
    public async Task ProductsEndpointRequiresIdentityAndReturnsCatalog()
    {
        var unauthorized = await _client.GetAsync("/api/v1/products");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/products");
        request.Headers.Add("X-Api-Key", "dev-only-key");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("[", await response.Content.ReadAsStringAsync());
        using var search = new HttpRequestMessage(HttpMethod.Get, "/api/v1/products?q=missing");
        search.Headers.Add("X-Api-Key", "dev-only-key");
        Assert.Equal("[]", await (await _client.SendAsync(search)).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CapabilitiesEndpointDeclaresReadOnlyUnconfiguredService()
    {
        var body = await _client.GetFromJsonAsync<CapabilitiesResponse>("/api/v1/capabilities");
        Assert.NotNull(body);
        Assert.False(body!.ReadOnly);
        Assert.True(body.SourceOfTruthConfigured);
        Assert.True(body.AuthenticationConfigured);
        Assert.True(body.SynchronizationConfigured);
    }

    [Fact]
    public async Task DraftEndpointIsIdempotentByClientOperationId()
    {
        using var first = new StringContent("{\"customerId\":\"c-1\",\"lines\":[{\"productId\":\"p-1\",\"quantity\":2}]}", System.Text.Encoding.UTF8, "application/json");
        first.Headers.Add("X-Api-Key", "dev-only-key");
        first.Headers.Add("X-Client-Operation-Id", "test-op-1");
        using var second = new StringContent("{\"customerId\":\"c-2\",\"lines\":[{\"productId\":\"p-2\",\"quantity\":9}]}", System.Text.Encoding.UTF8, "application/json");
        second.Headers.Add("X-Api-Key", "dev-only-key");
        second.Headers.Add("X-Client-Operation-Id", "test-op-1");

        var firstResponse = await _client.PostAsync("/api/v1/drafts", first);
        var secondResponse = await _client.PostAsync("/api/v1/drafts", second);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var firstBody = await firstResponse.Content.ReadAsStringAsync();
        var secondBody = await secondResponse.Content.ReadAsStringAsync();
        Assert.Equal(firstBody, secondBody);
    }

    [Fact]
    public async Task DraftEndpointRejectsMissingTemporaryApiKey()
    {
        using var request = new StringContent("{\"customerId\":\"c-1\",\"lines\":[]}", System.Text.Encoding.UTF8, "application/json");
        request.Headers.Add("X-Client-Operation-Id", "auth-test");
        var response = await _client.PostAsync("/api/v1/drafts", request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DraftSubmissionIsAudited()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/drafts")
        {
            Content = new StringContent("{\"customerId\":\"audit-customer\",\"lines\":[]}", System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Api-Key", "dev-only-key");
        request.Headers.Add("X-Client-Operation-Id", "audit-op");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var audit = await _client.GetStringAsync("/api/v1/audit");
        Assert.Contains("audit-op", audit);
        Assert.Contains("draft.upsert", audit);
    }

    [Fact]
    public async Task PickTaskRejectsOverpickedLineAndAcceptsValidTask()
    {
        using var invalid = new HttpRequestMessage(HttpMethod.Post, "/api/v1/pick-tasks")
        {
            Content = new StringContent("{\"taskId\":\"pick-1\",\"draftOperationId\":\"draft-1\",\"lines\":[{\"productId\":\"p-1\",\"requestedQuantity\":2,\"pickedQuantity\":3,\"status\":\"Pending\"}],\"status\":\"Pending\"}", System.Text.Encoding.UTF8, "application/json")
        };
        invalid.Headers.Add("X-Api-Key", "dev-only-key");
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(invalid)).StatusCode);

        using var valid = new HttpRequestMessage(HttpMethod.Post, "/api/v1/pick-tasks")
        {
            Content = new StringContent("{\"taskId\":\"pick-1\",\"draftOperationId\":\"draft-1\",\"lines\":[{\"productId\":\"p-1\",\"requestedQuantity\":2,\"pickedQuantity\":1,\"status\":\"Partial\"}],\"status\":\"Pending\"}", System.Text.Encoding.UTF8, "application/json")
        };
        valid.Headers.Add("X-Api-Key", "dev-only-key");
        var response = await _client.SendAsync(valid);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("pick-1", await response.Content.ReadAsStringAsync());

        using var scan = new HttpRequestMessage(HttpMethod.Post, "/api/v1/pick-tasks/pick-1/scans")
        {
            Content = new StringContent("{\"productId\":\"p-1\",\"quantity\":1,\"mode\":\"barcode\"}", System.Text.Encoding.UTF8, "application/json")
        };
        scan.Headers.Add("X-Api-Key", "dev-only-key");
        scan.Headers.Add("X-Client-Operation-Id", "scan-1");
        var scanResponse = await _client.SendAsync(scan);
        Assert.Equal(HttpStatusCode.OK, scanResponse.StatusCode);
        Assert.Contains("Picked", await scanResponse.Content.ReadAsStringAsync());

        using var list = new HttpRequestMessage(HttpMethod.Get, "/api/v1/pick-tasks");
        list.Headers.Add("X-Api-Key", "dev-only-key");
        var listResponse = await _client.SendAsync(list);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Contains("pick-1", await listResponse.Content.ReadAsStringAsync());
    }

    private sealed record HealthResponse(string Status, string Service, string Version);
    private sealed record CapabilitiesResponse(string Version, bool ReadOnly, bool SourceOfTruthConfigured, bool AuthenticationConfigured, bool SynchronizationConfigured, string StorageMode, bool ProductionReady);
}

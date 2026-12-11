using System.Net.Http.Json;

namespace GenoCare.MobileClient;

public sealed record MobilePickTask(string TaskId, string DraftOperationId, IReadOnlyList<MobilePickTaskLine> Lines, string Status);
public sealed record MobilePickTaskLine(string ProductId, int RequestedQuantity, int PickedQuantity, string Status);
public sealed record MobilePickScan(string ProductId, int Quantity, string Mode);
public sealed record MobileCatalogProduct(string ProductId, string Code, string Name, int AvailableQuantity);

public sealed class GenoCareApiClient(HttpClient httpClient, string apiKey)
{
    public async Task<IReadOnlyList<MobileCatalogProduct>> ListProductsAsync(CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/v1/products");
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<IReadOnlyList<MobileCatalogProduct>>(cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<MobileCatalogProduct>> SearchProductsAsync(string query, CancellationToken cancellationToken = default)
    {
        var encodedQuery = Uri.EscapeDataString(query);
        using var request = CreateRequest(HttpMethod.Get, $"/api/v1/products?q={encodedQuery}");
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<IReadOnlyList<MobileCatalogProduct>>(cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<MobilePickTask>> ListPickTasksAsync(CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/v1/pick-tasks");
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<IReadOnlyList<MobilePickTask>>(cancellationToken) ?? [];
    }

    public async Task<MobilePickTask> SendScanAsync(string taskId, string clientOperationId, MobilePickScan scan, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/v1/pick-tasks/{Uri.EscapeDataString(taskId)}/scans");
        request.Headers.Add("X-Client-Operation-Id", clientOperationId);
        request.Content = JsonContent.Create(scan);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<MobilePickTask>(cancellationToken))!;
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-Api-Key", apiKey);
        return request;
    }
}

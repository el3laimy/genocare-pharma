using GenoCare.MobileClient;
using Xunit;

namespace GenoCare.MobileClient.Tests;

public sealed class MobileOutboxStoreTests
{
    [Fact]
    public async Task EnqueueIsIdempotentAndPersists()
    {
        var directory = Path.Combine(Path.GetTempPath(), "genocare-mobile-" + Guid.NewGuid().ToString("N"));
        try
        {
            var item = new QueuedScan("task-1", "scan-1", new MobilePickScan("product-1", 1, "barcode"));
            var store = new MobileOutboxStore(directory);
            await store.EnqueueAsync(item);
            await store.EnqueueAsync(item);
            var reloaded = new MobileOutboxStore(directory);
            var pending = await reloaded.PendingAsync();
            Assert.Single(pending);
            Assert.Equal("scan-1", pending[0].ClientOperationId);
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task FlushRemovesAcceptedScan()
    {
        var directory = Path.Combine(Path.GetTempPath(), "genocare-mobile-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new MobileOutboxStore(directory);
            await store.EnqueueAsync(new QueuedScan("task-1", "scan-2", new MobilePickScan("product-1", 1, "manual")));
            using var http = new HttpClient(new AcceptedScanHandler()) { BaseAddress = new Uri("http://localhost") };
            await store.FlushAsync(new GenoCareApiClient(http, "key"));
            Assert.Empty(await store.PendingAsync());
        }
        finally { Directory.Delete(directory, true); }
    }

    private sealed class AcceptedScanHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("{\"taskId\":\"task-1\",\"draftOperationId\":\"draft-1\",\"lines\":[],\"status\":\"Picked\"}")
            });
    }
}

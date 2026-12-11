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
}

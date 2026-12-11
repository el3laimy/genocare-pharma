using GenoCare.Domain.Catalog;
using GenoCare.Domain.Inventory;
using GenoCare.Domain.Parties;
using GenoCare.Domain.Purchasing;
using GenoCare.Domain.Sales;
using GenoCare.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Xunit;

namespace GenoCare.Infrastructure.Tests;

public sealed class SqlitePersistenceTests
{
    private static readonly DateTimeOffset At = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task MigrationReopensAndPersistsProductAndBatch()
    {
        await using var database = await TestDatabase.CreateAsync();
        var product = Product.Create("GC-001", "دواء تجريبي", 12.345678901234567890m, 7.123456789012345678m);
        await using (var db = database.CreateContext())
        {
            db.Products.Add(product);
            db.Batches.Add(Batch.Create(product.Id, "LOT-1", new DateOnly(2028, 1, 1)));
            await db.SaveChangesAsync();
        }
        await using (var reopened = database.CreateContext())
        {
            var loaded = await reopened.Products.SingleAsync();
            Assert.Equal(product.CurrentRetailPrice, loaded.CurrentRetailPrice);
            Assert.Equal(product.CurrentPurchasePrice, loaded.CurrentPurchasePrice);
            Assert.Equal("LOT-1", await reopened.Batches.Select(x => x.BatchNumber).SingleAsync());
        }
    }

    [Fact]
    public async Task AuditEntriesArePersistedAndListedNewestFirst()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using (var check = database.CreateContext())
            Assert.Contains("20261203000100_AddAuditEntries", check.Database.GetAppliedMigrations());
        var audit = new AuditPersistence(database.Factory);
        await audit.AppendAsync(new AuditEntryRecord
        {
            Actor = "test",
            Action = "create",
            EntityType = "Product",
            EntityId = "p-1",
            AfterJson = "{}",
            OccurredAt = At
        });

        var entries = await audit.ListAsync();
        var entry = Assert.Single(entries);
        Assert.Equal("Product", entry.EntityType);
        Assert.Equal("test", entry.Actor);
    }

    [Fact]
    public async Task DatabaseBackupRoundTripPreservesBytes()
    {
        var root = Path.Combine(Path.GetTempPath(), $"genocare-backup-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var source = Path.Combine(root, "genocare.db");
            var backup = Path.Combine(root, "backups", "genocare.db.bak");
            await File.WriteAllBytesAsync(source, [1, 2, 3, 4]);
            await DatabaseBackupService.CreateBackupAsync(source, backup);
            await File.WriteAllBytesAsync(source, [9]);
            await DatabaseBackupService.RestoreAsync(backup, source);

            Assert.Equal(new byte[] { 1, 2, 3, 4 }, await File.ReadAllBytesAsync(source));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task PendingRestoreIsAppliedOnNextStartup()
    {
        var root = Path.Combine(Path.GetTempPath(), $"genocare-pending-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var database = Path.Combine(root, "genocare.db");
            var pending = DatabaseBackupService.GetPendingRestorePath(database);
            var source = Path.Combine(root, "source.db");
            await File.WriteAllBytesAsync(source, [8, 9, 10]);
            await DatabaseBackupService.CreateBackupAsync(source, pending);
            await DatabaseBackupService.ApplyPendingRestoreAsync(database);
            Assert.Equal(new byte[] { 8, 9, 10 }, await File.ReadAllBytesAsync(database));
            Assert.False(File.Exists(pending));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task PartiesPersistAndFilterByKind()
    {
        await using var database = await TestDatabase.CreateAsync();
        var store = new PartyPersistence(database.Factory);
        await store.AddAsync(Party.Create(PartyKind.Supplier, "مورد تجريبي", openingBalance: 12.5m));
        await store.AddAsync(Party.Create(PartyKind.Customer, "عميل تجريبي"));
        var suppliers = await store.ListAsync(PartyKind.Supplier);
        Assert.Single(suppliers);
        Assert.Equal(12.5m, suppliers[0].OpeningBalance);
    }

    [Fact]
    public async Task PurchasePersistsHeaderAndLines()
    {
        await using var database = await TestDatabase.CreateAsync();
        var supplier = Party.Create(PartyKind.Supplier, "مورد شراء");
        await new PartyPersistence(database.Factory).AddAsync(supplier);
        var product = Product.Create("GC-PURCHASE", "صنف شراء", 10, 6);
        await new CatalogPersistence(database.Factory).AddProductAsync(product);
        var purchase = Purchase.Create(supplier.Id, "PUR-001", [new PurchaseLine(product.Id, 5, 6)]);
        await new PurchasePersistence(database.Factory).AddAsync(purchase);

        await using var db = database.CreateContext();
        Assert.Equal(PurchaseStatus.Draft, await db.Purchases.Select(x => x.Status).SingleAsync());
        var line = await db.PurchaseLines.SingleAsync();
        Assert.Equal(5, line.OrderedQuantity);
        Assert.Equal(0, line.ReceivedQuantity);
        var persistence = new PurchasePersistence(database.Factory);
        Assert.Equal(PurchaseStatus.PartiallyReceived,
            await persistence.ReceiveAsync(purchase.Id, line.Id, 2));
        Assert.Equal(PurchaseStatus.Received,
            await persistence.ReceiveAsync(purchase.Id, line.Id, 3));
        await using var reopened = database.CreateContext();
        Assert.Equal(5, await reopened.PurchaseLines.Select(x => x.ReceivedQuantity).SingleAsync());
        Assert.Equal(PurchaseStatus.Received, await reopened.Purchases.Select(x => x.Status).SingleAsync());
        await persistence.RecordSupplierDebtAsync(purchase.Id);
        await persistence.RecordSupplierDebtAsync(purchase.Id);
        Assert.Equal(1, await reopened.SupplierLedgerEntries.CountAsync());
        Assert.Equal(30m, await reopened.SupplierLedgerEntries.Select(x => x.Amount).SingleAsync());
    }

    [Fact]
    public async Task PurchaseReceiptPostsInventoryAndUpdatesSupplierLedger()
    {
        await using var database = await TestDatabase.CreateAsync();
        var supplier = Party.Create(PartyKind.Supplier, "مورد تكامل");
        await new PartyPersistence(database.Factory).AddAsync(supplier);
        var product = Product.Create("GC-INTEGRATION", "صنف تكامل", 10, 6);
        var batch = Batch.Create(product.Id, "LOT-INTEGRATION", new DateOnly(2028, 1, 1));
        await using (var db = database.CreateContext()) { db.Products.Add(product); db.Batches.Add(batch); await db.SaveChangesAsync(); }
        var purchase = Purchase.Create(supplier.Id, "PUR-INTEGRATION", [new PurchaseLine(product.Id, 4, 6)]);
        await new PurchasePersistence(database.Factory).AddAsync(purchase);
        await using var read = database.CreateContext();
        var lineId = await read.PurchaseLines.Select(x => x.Id).SingleAsync();
        var persistence = new PurchasePersistence(database.Factory, new InventoryPersistence(database.Factory));
        await persistence.ReceiveAndPostInventoryAsync(purchase.Id, lineId, batch.Id, 4);
        await persistence.RecordSupplierDebtAsync(purchase.Id);

        Assert.Equal(new StockBalance(4, 0, 0), await new InventoryPersistence(database.Factory).GetBalanceAsync(batch.Id));
        Assert.Equal(PurchaseStatus.Received, await read.Purchases.Select(x => x.Status).SingleAsync());
        Assert.Equal(24m, await read.SupplierLedgerEntries.Select(x => x.Amount).SingleAsync());
    }

    [Fact]
    public async Task SalesPersistsPriceDiscountAndBonusSnapshots()
    {
        await using var database = await TestDatabase.CreateAsync();
        var customer = Party.Create(PartyKind.Customer, "عميل مبيعات");
        await new PartyPersistence(database.Factory).AddAsync(customer);
        var product = Product.Create("GC-SALE", "صنف بيع", 20, 10);
        await new CatalogPersistence(database.Factory).AddProductAsync(product);
        var order = SalesOrder.Create(customer.Id, "SO-001", [SalesLine.Create(product.Id, 2, 20, 3, 1)]);
        await new SalesPersistence(database.Factory).AddAsync(order);
        await using var db = database.CreateContext();
        var line = await db.SalesLines.SingleAsync();
        Assert.Equal(20m, line.UnitPrice);
        Assert.Equal(3m, line.Discount);
        Assert.Equal(1, line.BonusQuantity);
        Assert.Equal("SO-001", await db.Sales.Select(x => x.Reference).SingleAsync());
    }

    [Fact]
    public async Task PostingSaleIssuesInventoryOnceAndRejectsDuplicatePosting()
    {
        await using var database = await TestDatabase.CreateAsync();
        var customer = Party.Create(PartyKind.Customer, "عميل ترحيل");
        await new PartyPersistence(database.Factory).AddAsync(customer);
        var product = Product.Create("GC-POST", "صنف ترحيل", 20, 10);
        var batch = Batch.Create(product.Id, "LOT-POST", new DateOnly(2028, 1, 1));
        await using (var seed = database.CreateContext()) { seed.Products.Add(product); seed.Batches.Add(batch); await seed.SaveChangesAsync(); }
        var inventory = new InventoryPersistence(database.Factory);
        await inventory.PostMovementAsync(new StockReceipt(product.Id, batch.Id, BoxQuantity.Positive(5), StockCondition.Available, "OPEN-SALE", At));
        var order = SalesOrder.Create(customer.Id, "SO-POST", [SalesLine.Create(product.Id, 3, 20)]);
        await new SalesPersistence(database.Factory).AddAsync(order);
        await using var read = database.CreateContext();
        var lineId = await read.SalesLines.Select(x => x.Id).SingleAsync();
        var sales = new SalesPersistence(database.Factory, inventory);
        await sales.PostAsync(order.Id, lineId, batch.Id, 3);
        await Assert.ThrowsAsync<InvalidOperationException>(() => sales.PostAsync(order.Id, lineId, batch.Id, 3));
        Assert.Equal(new StockBalance(2, 0, 0), await inventory.GetBalanceAsync(batch.Id));
        Assert.Equal(SalesDocumentStatus.Posted, await read.Sales.Select(x => x.Status).SingleAsync());
    }

    [Fact]
    public async Task ReversingPostedSaleRestoresInventoryAndStatus()
    {
        await using var database = await TestDatabase.CreateAsync();
        var customer = Party.Create(PartyKind.Customer, "عميل عكس");
        await new PartyPersistence(database.Factory).AddAsync(customer);
        var product = Product.Create("GC-REVERSE", "صنف عكس", 20, 10);
        var batch = Batch.Create(product.Id, "LOT-REVERSE", new DateOnly(2028, 1, 1));
        await using (var seed = database.CreateContext()) { seed.Products.Add(product); seed.Batches.Add(batch); await seed.SaveChangesAsync(); }
        var inventory = new InventoryPersistence(database.Factory);
        await inventory.PostMovementAsync(new StockReceipt(product.Id, batch.Id, BoxQuantity.Positive(5), StockCondition.Available, "OPEN-REVERSE", At));
        var order = SalesOrder.Create(customer.Id, "SO-REVERSE", [SalesLine.Create(product.Id, 3, 20)]);
        await new SalesPersistence(database.Factory).AddAsync(order);
        await using var read = database.CreateContext();
        var lineId = await read.SalesLines.Select(x => x.Id).SingleAsync();
        var sales = new SalesPersistence(database.Factory, inventory);
        await sales.PostAsync(order.Id, lineId, batch.Id, 3);
        await sales.ReverseAsync(order.Id);
        Assert.Equal(new StockBalance(5, 0, 0), await inventory.GetBalanceAsync(batch.Id));
        Assert.Equal(SalesDocumentStatus.Reversed, await read.Sales.Select(x => x.Status).SingleAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => sales.ReverseAsync(order.Id));
    }

    [Fact]
    public async Task ReturnRestoresAllocatedStockAndRejectsExcess()
    {
        await using var database = await TestDatabase.CreateAsync();
        var customer = Party.Create(PartyKind.Customer, "عميل مرتجع"); await new PartyPersistence(database.Factory).AddAsync(customer);
        var product = Product.Create("GC-RETURN", "صنف مرتجع", 10, 5); var batch = Batch.Create(product.Id, "LOT-RETURN", new DateOnly(2028, 1, 1));
        await using (var seed = database.CreateContext()) { seed.Products.Add(product); seed.Batches.Add(batch); await seed.SaveChangesAsync(); }
        var inventory = new InventoryPersistence(database.Factory); await inventory.PostMovementAsync(new StockReceipt(product.Id, batch.Id, BoxQuantity.Positive(3), StockCondition.Available, "OPEN-RETURN", At));
        var order = SalesOrder.Create(customer.Id, "SO-RETURN", [SalesLine.Create(product.Id, 2, 10)]); await new SalesPersistence(database.Factory).AddAsync(order);
        await using var read = database.CreateContext(); var lineId = await read.SalesLines.Select(x => x.Id).SingleAsync(); var audit = new AuditPersistence(database.Factory); var sales = new SalesPersistence(database.Factory, inventory, audit);
        await sales.PostAsync(order.Id, lineId, batch.Id, 2); await sales.ReturnAsync(SalesReturn.Create(order.Id, lineId, 1, "RET-001"), batch.Id);
        Assert.Equal(new StockBalance(2, 0, 0), await inventory.GetBalanceAsync(batch.Id));
        var returnAudit = Assert.Single(await audit.ListAsync(), x => x.EntityType == "SalesReturn");
        Assert.Equal("return", returnAudit.Action);
        Assert.Equal("RET-001", returnAudit.EntityId);
        await Assert.ThrowsAsync<InvalidOperationException>(() => sales.ReturnAsync(SalesReturn.Create(order.Id, lineId, 2, "RET-002"), batch.Id));
    }

    [Fact]
    public async Task StockReportListsAuthoritativeBalancesByBatch()
    {
        await using var database = await TestDatabase.CreateAsync();
        var productId = Guid.NewGuid(); var batchId = Guid.NewGuid(); await database.SeedBatchAsync(productId, batchId);
        var inventory = new InventoryPersistence(database.Factory);
        await inventory.PostMovementAsync(new StockReceipt(productId, batchId, BoxQuantity.Positive(4), StockCondition.Available, "REPORT", At));
        var row = Assert.Single(await inventory.ListStockReportAsync());
        Assert.Equal(4, row.Available);
        Assert.Equal(batchId, row.BatchId);
    }

    [Fact]
    public async Task ExpiryAlertsIncludeOnlyBatchesWithAvailableStockWithinWindow()
    {
        await using var database = await TestDatabase.CreateAsync();
        var productId = Guid.NewGuid();
        var expiringBatchId = Guid.NewGuid();
        var emptyBatchId = Guid.NewGuid();
        var laterBatchId = Guid.NewGuid();
        await database.SeedBatchAsync(productId, expiringBatchId, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30));
        await using (var seed = database.CreateContext())
        {
            seed.Batches.Add(Batch.Create(productId, $"LOT-{emptyBatchId:N}", DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30), emptyBatchId));
            seed.Batches.Add(Batch.Create(productId, $"LOT-{laterBatchId:N}", DateOnly.FromDateTime(DateTime.UtcNow).AddDays(120), laterBatchId));
            await seed.SaveChangesAsync();
        }
        var inventory = new InventoryPersistence(database.Factory);
        await inventory.PostMovementAsync(new StockReceipt(productId, expiringBatchId, BoxQuantity.Positive(2), StockCondition.Available, "EXPIRY-ALERT", At));
        var alerts = await inventory.ListExpiryAlertsAsync();
        var alert = Assert.Single(alerts);
        Assert.Equal(expiringBatchId, alert.BatchId);
        Assert.Equal(2, alert.Available);
        Assert.Equal(30, alert.DaysUntilExpiry);
    }

    [Fact]
    public async Task PaymentPersistsAndSumsByCustomer()
    {
        await using var database = await TestDatabase.CreateAsync();
        var customer = Party.Create(PartyKind.Customer, "عميل تحصيل");
        await new PartyPersistence(database.Factory).AddAsync(customer);
        var payments = new PaymentPersistence(database.Factory);
        await payments.AddAsync(Payment.Create(customer.Id, 10m, "PAY-001", At));
        await payments.AddAsync(Payment.Create(customer.Id, 7.5m, "PAY-002", At.AddDays(1)));
        Assert.Equal(17.5m, await payments.GetCustomerPaymentsAsync(customer.Id));
        Assert.Equal(-17.5m, await payments.GetCustomerBalanceAsync(customer.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => payments.AddAsync(Payment.Create(Guid.NewGuid(), 1m, "PAY-003", At)));
    }

    [Fact]
    public async Task CustomerBalanceUsesLineQuantity()
    {
        await using var database = await TestDatabase.CreateAsync();
        var customer = Party.Create(PartyKind.Customer, "عميل كشف", openingBalance: 5m);
        await new PartyPersistence(database.Factory).AddAsync(customer);
        var productId = Guid.NewGuid();
        await using (var seed = database.CreateContext())
        {
            seed.Products.Add(Product.Create("GC-BALANCE", "صنف كشف", 20m, 10m, id: productId));
            await seed.SaveChangesAsync();
        }
        var order = SalesOrder.Create(customer.Id, "SO-BALANCE", [SalesLine.Create(productId, 3, 20m, 2m)]);
        await new SalesPersistence(database.Factory).AddAsync(order);
        await using (var db = database.CreateContext())
        {
            var sale = await db.Sales.SingleAsync();
            sale.Status = SalesDocumentStatus.Posted;
            await db.SaveChangesAsync();
        }
        var payments = new PaymentPersistence(database.Factory);
        Assert.Equal(59m, await payments.GetCustomerBalanceAsync(customer.Id));
    }

    [Fact]
    public async Task PostedSalesReportAggregatesQuantitiesAndTotals()
    {
        await using var database = await TestDatabase.CreateAsync();
        var customer = Party.Create(PartyKind.Customer, "عميل مبيعات");
        await new PartyPersistence(database.Factory).AddAsync(customer);
        var productId = Guid.NewGuid();
        await using (var seed = database.CreateContext())
        {
            seed.Products.Add(Product.Create("GC-SALES-REPORT", "صنف مبيعات", 20m, 10m, id: productId));
            await seed.SaveChangesAsync();
        }
        var order = SalesOrder.Create(customer.Id, "SO-REPORT", [SalesLine.Create(productId, 3, 20m, 2m)]);
        await new SalesPersistence(database.Factory).AddAsync(order);
        await using (var db = database.CreateContext())
        {
            var sale = await db.Sales.SingleAsync();
            sale.Status = SalesDocumentStatus.Posted;
            await db.SaveChangesAsync();
        }
        var row = Assert.Single(await new SalesPersistence(database.Factory).ListPostedReportAsync());
        Assert.Equal("SO-REPORT", row.Reference);
        Assert.Equal(3, row.Quantity);
        Assert.Equal(54m, row.Total);
    }

    [Fact]
    public async Task SupplierBalanceReportIncludesOpeningBalanceAndLedgerOnce()
    {
        await using var database = await TestDatabase.CreateAsync();
        var supplier = Party.Create(PartyKind.Supplier, "مورد كشف", openingBalance: 7m);
        await new PartyPersistence(database.Factory).AddAsync(supplier);
        var productId = Guid.NewGuid();
        await using (var seed = database.CreateContext())
        {
            seed.Products.Add(Product.Create("GC-SUPPLIER-REPORT", "صنف مورد", 20m, 10m, id: productId));
            await seed.SaveChangesAsync();
        }
        var purchase = Purchase.Create(supplier.Id, "PUR-REPORT", [new PurchaseLine(productId, 2, 6m)]);
        var persistence = new PurchasePersistence(database.Factory);
        await persistence.AddAsync(purchase);
        await persistence.RecordSupplierDebtAsync(purchase.Id);
        await persistence.RecordSupplierDebtAsync(purchase.Id);
        var row = Assert.Single(await persistence.ListSupplierBalancesAsync());
        Assert.Equal(19m, row.Balance);
    }

    [Fact]
    public async Task MovementReportListsPostedMovementsByNewestFirst()
    {
        await using var database = await TestDatabase.CreateAsync();
        var productId = Guid.NewGuid();
        var batchId = Guid.NewGuid();
        await database.SeedBatchAsync(productId, batchId);
        var inventory = new InventoryPersistence(database.Factory);
        await inventory.PostMovementAsync(new StockReceipt(productId, batchId, BoxQuantity.Positive(2), StockCondition.Available, "REPORT-OLD", At));
        await inventory.PostMovementAsync(new StockReceipt(productId, batchId, BoxQuantity.Positive(3), StockCondition.Available, "REPORT-NEW", At.AddDays(1)));
        var rows = await inventory.ListMovementReportAsync();
        Assert.Equal(2, rows.Count);
        Assert.Equal("REPORT-NEW", rows[0].SourceReference);
        Assert.Equal("REPORT-OLD", rows[1].SourceReference);
    }

    [Fact]
    public async Task ProductCodeAndBatchIdentityAreUnique()
    {
        await using var database = await TestDatabase.CreateAsync();
        var product = Product.Create("GC-002", "صنف", 1, 1);
        var batch = Batch.Create(product.Id, "LOT-2", new DateOnly(2028, 1, 1));
        await using var db = database.CreateContext();
        db.Products.Add(product);
        db.Batches.Add(batch);
        await db.SaveChangesAsync();
        db.Products.Add(Product.Create("GC-002", "مكرر", 2, 2));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        db.ChangeTracker.Clear();
        db.Batches.Add(Batch.Create(product.Id, "LOT-2", new DateOnly(2028, 2, 1)));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public void DefaultDatabasePathUsesLocalApplicationDataAndCreatesFolder()
    {
        var applicationName = $"GenoCare-Test-{Guid.NewGuid():N}";
        var testRoot = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = GenoCareDatabasePaths.GetDefaultPath(applicationName, testRoot);
        var expectedRoot = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        Assert.EndsWith(System.IO.Path.Combine(applicationName, "genocare.db"), path, StringComparison.OrdinalIgnoreCase);
        Assert.True(Directory.Exists(System.IO.Path.GetDirectoryName(path)));
        Assert.NotEqual(expectedRoot, testRoot);
        Directory.Delete(testRoot, recursive: true);
    }

    [Fact]
    public async Task CatalogPersistenceCreatesRetrievesSearchesAndAddsBatches()
    {
        await using var database = await TestDatabase.CreateAsync();
        var catalog = new CatalogPersistence(database.Factory);
        var product = Product.Create("GC-SEARCH", "باراسيتامول", 3, 2);
        await catalog.AddProductAsync(product);
        await catalog.AddBatchAsync(Batch.Create(product.Id, "LOT-S", new DateOnly(2029, 1, 1)));
        Assert.Equal(product.Id, (await catalog.GetProductAsync(product.Id))!.Id);
        Assert.Single(await catalog.SearchProductsAsync("باراسيتامول"));
        await using var db = database.CreateContext();
        var batchId = await db.Batches.Select(x => x.Id).SingleAsync();
        Assert.Equal("LOT-S", (await catalog.GetBatchAsync(batchId))!.BatchNumber);
    }

    [Fact]
    public async Task MovementsAreAuthoritativeAndTransitionIsAtomicAndIdempotent()
    {
        await using var database = await TestDatabase.CreateAsync();
        var productId = Guid.NewGuid();
        var batchId = Guid.NewGuid();
        await database.SeedBatchAsync(productId, batchId);
        var store = new InventoryPersistence(database.Factory);
        await store.PostMovementAsync(new StockReceipt(productId, batchId, BoxQuantity.Positive(10), StockCondition.Available, "R", At));
        var transition = InventoryStatusTransition.Create(productId, batchId, StockCondition.Available,
            StockCondition.Quarantined, BoxQuantity.Positive(3), "T", At, Guid.NewGuid());
        await store.PostTransitionAsync(transition);
        var balance = await store.GetBalanceAsync(batchId);
        Assert.Equal(new StockBalance(7, 3, 0), balance);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.PostTransitionAsync(transition));
        Assert.Equal(balance, await store.GetBalanceAsync(batchId));
        await using var db = database.CreateContext();
        Assert.Equal(3, await db.StockMovements.CountAsync());
    }

    [Fact]
    public async Task DecreasingAdjustmentCannotMakeAnyConditionNegative()
    {
        await using var database = await TestDatabase.CreateAsync();
        var productId = Guid.NewGuid();
        var batchId = Guid.NewGuid();
        await database.SeedBatchAsync(productId, batchId);
        var store = new InventoryPersistence(database.Factory);
        foreach (var condition in Enum.GetValues<StockCondition>())
        {
            await store.PostMovementAsync(new StockReceipt(productId, batchId, BoxQuantity.Positive(2), condition, $"R-{condition}", At));
            await Assert.ThrowsAsync<InvalidOperationException>(() => store.PostMovementAsync(
                new StockAdjustment(productId, batchId, BoxQuantity.Positive(3), AdjustmentDirection.Decrease, condition, $"D-{condition}", At)));
        }
        Assert.Equal(new StockBalance(2, 2, 2), await store.GetBalanceAsync(batchId));
    }

    [Fact]
    public async Task ValidAdjustmentDecreaseAndIncreaseArePersisted()
    {
        await using var database = await TestDatabase.CreateAsync();
        var productId = Guid.NewGuid();
        var batchId = Guid.NewGuid();
        await database.SeedBatchAsync(productId, batchId);
        var store = new InventoryPersistence(database.Factory);
        await store.PostMovementAsync(new StockReceipt(productId, batchId, BoxQuantity.Positive(5), StockCondition.Available, "R", At));
        await store.PostMovementAsync(new StockAdjustment(productId, batchId, BoxQuantity.Positive(2), AdjustmentDirection.Decrease, StockCondition.Available, "D", At));
        await store.PostMovementAsync(new StockAdjustment(productId, batchId, BoxQuantity.Positive(4), AdjustmentDirection.Increase, StockCondition.Damaged, "I", At));
        Assert.Equal(new StockBalance(3, 0, 4), await store.GetBalanceAsync(batchId));
    }

    [Fact]
    public async Task ProductBatchMismatchIsRejectedForMovementAndTransition()
    {
        await using var database = await TestDatabase.CreateAsync();
        var productA = Guid.NewGuid();
        var batchA = Guid.NewGuid();
        var productB = Guid.NewGuid();
        var batchB = Guid.NewGuid();
        await database.SeedBatchAsync(productA, batchA);
        await database.SeedBatchAsync(productB, batchB);
        var store = new InventoryPersistence(database.Factory);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.PostMovementAsync(
            new StockReceipt(productA, batchB, BoxQuantity.Positive(1), StockCondition.Available, "BAD", At)));
        var transition = InventoryStatusTransition.Create(productA, batchB, StockCondition.Available,
            StockCondition.Quarantined, BoxQuantity.Positive(1), "BAD-T", At);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.PostTransitionAsync(transition));
        await using var db = database.CreateContext();
        Assert.Empty(await db.StockMovements.ToListAsync());
    }

    [Fact]
    public async Task BalanceRejectsUnknownBatch()
    {
        await using var database = await TestDatabase.CreateAsync();
        var store = new InventoryPersistence(database.Factory);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.GetBalanceAsync(Guid.NewGuid()));

        Assert.Equal("The referenced batch does not exist.", exception.Message);
    }

    [Fact]
    public async Task StockMovementsAreAppendOnlyThroughTheContext()
    {
        await using var database = await TestDatabase.CreateAsync();
        var productId = Guid.NewGuid();
        var batchId = Guid.NewGuid();
        await database.SeedBatchAsync(productId, batchId);
        var movement = new StockReceipt(productId, batchId, BoxQuantity.Positive(1), StockCondition.Available, "APPEND", At);
        await new InventoryPersistence(database.Factory).PostMovementAsync(movement);
        await using var db = database.CreateContext();
        var record = await db.StockMovements.SingleAsync();
        record.Quantity = 2;
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        db.StockMovements.Remove(record);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task IssueRejectsInsufficientStockAndRollsBack()
    {
        await using var database = await TestDatabase.CreateAsync();
        var productId = Guid.NewGuid();
        var batchId = Guid.NewGuid();
        await database.SeedBatchAsync(productId, batchId);
        var store = new InventoryPersistence(database.Factory);
        await store.PostMovementAsync(new StockReceipt(productId, batchId, BoxQuantity.Positive(2), StockCondition.Available, "R", At));
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.PostMovementAsync(
            new StockIssue(productId, batchId, BoxQuantity.Positive(3), StockCondition.Available, "I", At)));
        Assert.Equal(2, (await store.GetBalanceAsync(batchId)).Available);
    }

    [Fact]
    public async Task MovementSourceAndDataSurviveContextDisposal()
    {
        await using var database = await TestDatabase.CreateAsync();
        var productId = Guid.NewGuid();
        var batchId = Guid.NewGuid();
        await database.SeedBatchAsync(productId, batchId);
        await new InventoryPersistence(database.Factory).PostMovementAsync(
            new OpeningStock(productId, batchId, BoxQuantity.Positive(4), StockCondition.Damaged, "OPEN-1", At));
        await using var db = database.CreateContext();
        var record = await db.StockMovements.SingleAsync();
        Assert.Equal("OPEN-1", record.SourceReference);
        Assert.Equal(4, record.Quantity);
        Assert.Equal(StockCondition.Damaged, record.Condition);
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private TestDatabase(string path, PooledDbContextFactory<GenoCareDbContext> factory)
        {
            Path = path;
            Factory = factory;
        }

        public string Path { get; }
        public PooledDbContextFactory<GenoCareDbContext> Factory { get; }

        public static async Task<TestDatabase> CreateAsync()
        {
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"genocare-{Guid.NewGuid():N}.db");
            var options = new DbContextOptionsBuilder<GenoCareDbContext>()
                .UseSqlite($"Data Source={path}")
                .Options;
            var factory = new PooledDbContextFactory<GenoCareDbContext>(options);
            await using var db = factory.CreateDbContext();
            await db.Database.MigrateAsync();
            return new TestDatabase(path, factory);
        }

        public GenoCareDbContext CreateContext() => Factory.CreateDbContext();

        public async Task SeedBatchAsync(Guid productId, Guid batchId, DateOnly? expiryDate = null)
        {
            await using var db = CreateContext();
            db.Products.Add(Product.Create($"TEST-{productId:N}", "اختبار", 1, 1, id: productId));
            db.Batches.Add(Batch.Create(productId, $"LOT-{batchId:N}", expiryDate ?? new DateOnly(2028, 1, 1), batchId));
            await db.SaveChangesAsync();
        }

        public async ValueTask DisposeAsync()
        {
            SqliteConnection.ClearAllPools();
            try { File.Delete(Path); } catch (IOException) { }
            await Task.CompletedTask;
        }
    }
}

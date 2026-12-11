using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenoCare.Infrastructure.Persistence;
using GenoCare.Domain.Inventory;

namespace GenoCare.Desktop.ViewModels;

public partial class ReportPageViewModel(InventoryPersistence inventory, PaymentPersistence payments, SalesPersistence sales, PurchasePersistence purchases) : ObservableObject
{
    public ObservableCollection<StockReportItem> Stock { get; } = [];
    public ObservableCollection<ExpiryAlertItem> ExpiryAlerts { get; } = [];
    public ObservableCollection<CustomerBalanceItem> CustomerBalances { get; } = [];
    public ObservableCollection<SalesReportItem> Sales { get; } = [];
    public ObservableCollection<SupplierBalanceItem> SupplierBalances { get; } = [];
    public ObservableCollection<StockMovementItem> Movements { get; } = [];

    [ObservableProperty] public partial string ErrorMessage { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsBusy { get; set; }
    [ObservableProperty] public partial string BackupMessage { get; set; } = string.Empty;
    [ObservableProperty] public partial string RestorePath { get; set; } = string.Empty;

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            Stock.Clear();
            foreach (var row in await inventory.ListStockReportAsync())
                Stock.Add(new StockReportItem(row.ProductId, row.BatchId, row.ExpiryDate, row.Available, row.Quarantined, row.Damaged));

            ExpiryAlerts.Clear();
            foreach (var row in await inventory.ListExpiryAlertsAsync())
                ExpiryAlerts.Add(new ExpiryAlertItem(row.ProductId, row.BatchId, row.ExpiryDate, row.Available, row.DaysUntilExpiry));

            CustomerBalances.Clear();
            foreach (var row in await payments.ListCustomerBalancesAsync())
                CustomerBalances.Add(new CustomerBalanceItem(row.CustomerName, row.Balance));

            Sales.Clear();
            foreach (var row in await sales.ListPostedReportAsync())
                Sales.Add(new SalesReportItem(row.Reference, row.CreatedAt, row.Quantity, row.Total));

            SupplierBalances.Clear();
            foreach (var row in await purchases.ListSupplierBalancesAsync())
                SupplierBalances.Add(new SupplierBalanceItem(row.SupplierName, row.Balance));

            Movements.Clear();
            foreach (var row in await inventory.ListMovementReportAsync())
                Movements.Add(new StockMovementItem(row.ProductId, row.BatchId, row.Kind, row.Direction, row.Quantity, row.SourceReference, row.OccurredAt));
        }
        catch (Exception)
        {
            ErrorMessage = "تعذر تحميل التقارير. تحقق من قاعدة البيانات وحاول مرة أخرى.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task BackupAsync()
    {
        IsBusy = true;
        BackupMessage = string.Empty;
        try
        {
            var databasePath = GenoCareDatabasePaths.GetDefaultPath();
            var backupDirectory = Path.Combine(Path.GetDirectoryName(databasePath)!, "backups");
            var backupPath = Path.Combine(backupDirectory, $"genocare-{DateTime.UtcNow:yyyyMMdd-HHmmss}.db.bak");
            await DatabaseBackupService.CreateBackupAsync(databasePath, backupPath);
            BackupMessage = $"تم إنشاء النسخة الاحتياطية: {backupPath}";
        }
        catch (Exception)
        {
            BackupMessage = "تعذر إنشاء النسخة الاحتياطية.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RestoreAsync()
    {
        if (string.IsNullOrWhiteSpace(RestorePath))
        {
            BackupMessage = "أدخل مسار ملف النسخة الاحتياطية أولًا.";
            return;
        }

        IsBusy = true;
        BackupMessage = string.Empty;
        try
        {
            var databasePath = GenoCareDatabasePaths.GetDefaultPath();
            var pendingPath = DatabaseBackupService.GetPendingRestorePath(databasePath);
            await DatabaseBackupService.CreateBackupAsync(RestorePath, pendingPath);
            BackupMessage = "تم تجهيز الاستعادة. سيُغلق التطبيق الآن، ثم تُطبق النسخة عند التشغيل التالي.";
            await Task.Delay(500);
            Environment.Exit(0);
        }
        catch (Exception)
        {
            BackupMessage = "تعذر تجهيز ملف الاستعادة. تحقق من المسار.";
            IsBusy = false;
        }
    }
}

public sealed record StockReportItem(Guid ProductId, Guid BatchId, DateOnly ExpiryDate, int Available, int Quarantined, int Damaged);
public sealed record ExpiryAlertItem(Guid ProductId, Guid BatchId, DateOnly ExpiryDate, int Available, int DaysUntilExpiry);
public sealed record CustomerBalanceItem(string CustomerName, decimal Balance);
public sealed record SalesReportItem(string Reference, DateTimeOffset CreatedAt, int Quantity, decimal Total);
public sealed record SupplierBalanceItem(string SupplierName, decimal Balance);
public sealed record StockMovementItem(Guid ProductId, Guid BatchId, PersistedMovementKind Kind, AdjustmentDirection? Direction, int Quantity, string SourceReference, DateTimeOffset OccurredAt);

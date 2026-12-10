using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenoCare.Infrastructure.Persistence;

namespace GenoCare.Desktop.ViewModels;

public partial class ReportPageViewModel(InventoryPersistence inventory) : ObservableObject
{
    public ObservableCollection<StockReportItem> Stock { get; } = [];
    public ObservableCollection<ExpiryAlertItem> ExpiryAlerts { get; } = [];

    [ObservableProperty] public partial string ErrorMessage { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsBusy { get; set; }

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
}

public sealed record StockReportItem(Guid ProductId, Guid BatchId, DateOnly ExpiryDate, int Available, int Quarantined, int Damaged);
public sealed record ExpiryAlertItem(Guid ProductId, Guid BatchId, DateOnly ExpiryDate, int Available, int DaysUntilExpiry);

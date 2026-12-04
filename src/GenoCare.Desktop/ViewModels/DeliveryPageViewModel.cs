using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenoCare.Domain.Sales;
using GenoCare.Infrastructure.Persistence;
using System.Collections.ObjectModel;
namespace GenoCare.Desktop.ViewModels;
public partial class DeliveryPageViewModel(SalesPersistence sales, DeliveryPersistence deliveries) : ObservableObject
{
 public ObservableCollection<SalesRecord> PostedSales { get; } = [];
 [ObservableProperty] public partial SalesRecord? SelectedSale { get; set; }
 [ObservableProperty] public partial string Representative { get; set; } = string.Empty;
 [ObservableProperty] public partial string? ErrorMessage { get; set; }
 [RelayCommand] public async Task LoadAsync(CancellationToken cancellationToken = default) { try { ErrorMessage = null; PostedSales.Clear(); foreach (var sale in await sales.ListAsync(cancellationToken)) if (sale.Status == SalesDocumentStatus.Posted) PostedSales.Add(sale); } catch (Exception exception) { ErrorMessage = exception.Message; } }
 [RelayCommand] public async Task CreateAsync(CancellationToken cancellationToken = default) { try { if (SelectedSale is null) throw new ArgumentException("اختر فاتورة مرحّلة."); await deliveries.CreateAsync(Delivery.Create(SelectedSale.Id, Representative), cancellationToken); Representative = string.Empty; } catch (Exception exception) { ErrorMessage = exception.Message; } }
}

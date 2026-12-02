using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenoCare.Domain.Purchasing;
using GenoCare.Application.Catalog;
using GenoCare.Domain.Catalog;
using GenoCare.Domain.Parties;
using GenoCare.Domain.Inventory;
using GenoCare.Infrastructure.Persistence;
using System.Collections.ObjectModel;

namespace GenoCare.Desktop.ViewModels;

public partial class PurchasePageViewModel(PurchasePersistence purchases, PartyPersistence parties, ProductCatalogUseCases catalog) : ObservableObject
{
    public ObservableCollection<PurchaseRecord> Purchases { get; } = [];
    public ObservableCollection<PartyRecord> Suppliers { get; } = [];
    public ObservableCollection<Product> Products { get; } = [];
    public ObservableCollection<PurchaseLineRecord> Lines { get; } = [];
    [ObservableProperty] public partial PartyRecord? SelectedSupplier { get; set; }
    [ObservableProperty] public partial Product? SelectedProduct { get; set; }
    [ObservableProperty] public partial PurchaseRecord? SelectedPurchase { get; set; }
    [ObservableProperty] public partial PurchaseLineRecord? SelectedLine { get; set; }
    [ObservableProperty] public partial string BatchIdText { get; set; } = string.Empty;
    [ObservableProperty] public partial string? ErrorMessage { get; set; }
    [ObservableProperty] public partial string Reference { get; set; } = string.Empty;
    [ObservableProperty] public partial string SupplierIdText { get; set; } = string.Empty;
    [ObservableProperty] public partial string ProductIdText { get; set; } = string.Empty;
    [ObservableProperty] public partial string QuantityText { get; set; } = "1";
    [ObservableProperty] public partial string UnitCostText { get; set; } = "0";

    [RelayCommand]
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try { ErrorMessage = null; Purchases.Clear(); Suppliers.Clear(); Products.Clear(); foreach (var purchase in await purchases.ListAsync(cancellationToken)) Purchases.Add(purchase); foreach (var supplier in await parties.ListAsync(PartyKind.Supplier, cancellationToken)) Suppliers.Add(supplier); foreach (var product in await catalog.SearchAsync(string.Empty, cancellationToken)) Products.Add(product); }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }

    [RelayCommand]
    public async Task AddAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var supplierId = SelectedSupplier?.Id ?? throw new ArgumentException("اختر المورد.");
            var productId = SelectedProduct?.Id ?? throw new ArgumentException("اختر الصنف.");
            if (!int.TryParse(QuantityText, out var quantity) || !decimal.TryParse(UnitCostText, out var unitCost))
                throw new ArgumentException("أدخل الكمية والتكلفة بشكل صحيح.");
            await purchases.AddAsync(Purchase.Create(supplierId, Reference, [new PurchaseLine(productId, quantity, unitCost)]), cancellationToken);
            await LoadAsync(cancellationToken);
            Reference = string.Empty;
        }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }

    partial void OnSelectedPurchaseChanged(PurchaseRecord? value)
    {
        _ = LoadLinesAsync(value?.Id);
    }

    private async Task LoadLinesAsync(Guid? purchaseId)
    {
        Lines.Clear();
        if (purchaseId is Guid id) foreach (var line in await purchases.ListLinesAsync(id)) Lines.Add(line);
    }

    [RelayCommand]
    public async Task ReceiveAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (SelectedPurchase is null || SelectedLine is null || !Guid.TryParse(BatchIdText, out var batchId))
                throw new ArgumentException("اختر الفاتورة والسطر وأدخل معرّف التشغيلة.");
            if (!int.TryParse(QuantityText, out var quantity)) throw new ArgumentException("أدخل كمية صحيحة.");
            if (!Guid.TryParse(BatchIdText, out var batchId)) throw new ArgumentException("أدخل معرّف التشغيلة.");
            await purchases.ReceiveAndPostInventoryAsync(SelectedPurchase.Id, SelectedLine.Id, batchId, quantity, cancellationToken: cancellationToken);
            await LoadAsync(cancellationToken);
            BatchIdText = string.Empty;
        }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }

    public static string StatusText(PurchaseStatus status) => status switch
    {
        PurchaseStatus.Draft => "مسودة",
        PurchaseStatus.PartiallyReceived => "استلام جزئي",
        PurchaseStatus.Received => "مستلمة بالكامل",
        _ => status.ToString()
    };
}

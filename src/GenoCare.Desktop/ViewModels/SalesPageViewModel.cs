using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenoCare.Infrastructure.Persistence;
using GenoCare.Application.Catalog;
using GenoCare.Domain.Catalog;
using GenoCare.Domain.Parties;
using GenoCare.Domain.Sales;
using GenoCare.Application.Sales;
using System.Collections.ObjectModel;

namespace GenoCare.Desktop.ViewModels;

public partial class SalesPageViewModel(SalesPersistence sales, PartyPersistence parties, ProductCatalogUseCases catalog, InventoryPersistence inventory) : ObservableObject
{
    public ObservableCollection<SalesRecord> Sales { get; } = [];
    public ObservableCollection<PartyRecord> Customers { get; } = [];
    public ObservableCollection<Product> Products { get; } = [];
    public ObservableCollection<FefoCandidate> FefoCandidates { get; } = [];
    [ObservableProperty] public partial SalesRecord? SelectedSale { get; set; }
    [ObservableProperty] public partial PartyRecord? SelectedCustomer { get; set; }
    [ObservableProperty] public partial Product? SelectedProduct { get; set; }
    [ObservableProperty] public partial string Reference { get; set; } = string.Empty;
    [ObservableProperty] public partial string QuantityText { get; set; } = "1";
    [ObservableProperty] public partial string PriceText { get; set; } = "0";
    [ObservableProperty] public partial string DiscountText { get; set; } = "0";
    [ObservableProperty] public partial string BonusText { get; set; } = "0";
    [ObservableProperty] public partial string ReturnLineIdText { get; set; } = string.Empty;
    [ObservableProperty] public partial string ReturnBatchIdText { get; set; } = string.Empty;
    [ObservableProperty] public partial string ReturnQuantityText { get; set; } = "1";
    [ObservableProperty] public partial string ReturnReference { get; set; } = string.Empty;
    [RelayCommand]
    public async Task SuggestFefoAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (SelectedProduct is null || !int.TryParse(QuantityText, out var quantity)) throw new ArgumentException("اختر الصنف وأدخل كمية صحيحة.");
            FefoCandidates.Clear();
            var bonus = int.TryParse(BonusText, out var parsedBonus) ? parsedBonus : 0;
            foreach (var candidate in FefoAllocator.Suggest(await inventory.ListFefoCandidatesAsync(SelectedProduct.Id, cancellationToken), checked(quantity + bonus))) FefoCandidates.Add(candidate);
        }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }
    [ObservableProperty] public partial string? ErrorMessage { get; set; }
    [RelayCommand]
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try { ErrorMessage = null; Sales.Clear(); Customers.Clear(); Products.Clear(); foreach (var sale in await sales.ListAsync(cancellationToken)) Sales.Add(sale); foreach (var customer in await parties.ListAsync(PartyKind.Customer, cancellationToken)) Customers.Add(customer); foreach (var product in await catalog.SearchAsync(string.Empty, cancellationToken)) Products.Add(product); }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }

    [RelayCommand]
    public async Task AddAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (SelectedCustomer is null || SelectedProduct is null) throw new ArgumentException("اختر العميل والصنف.");
            if (!int.TryParse(QuantityText, out var quantity) || !decimal.TryParse(PriceText, out var price) || !decimal.TryParse(DiscountText, out var discount) || !int.TryParse(BonusText, out var bonus)) throw new ArgumentException("بيانات الفاتورة غير صحيحة.");
            await sales.AddAsync(SalesOrder.Create(SelectedCustomer.Id, Reference, [SalesLine.Create(SelectedProduct.Id, quantity, price, discount, bonus)]), cancellationToken);
            await LoadAsync(cancellationToken); Reference = string.Empty;
        }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }

    [RelayCommand]
    public async Task ReverseAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (SelectedSale is null) throw new ArgumentException("اختر فاتورة مرحّلة.");
            await sales.ReverseAsync(SelectedSale.Id, cancellationToken);
            await LoadAsync(cancellationToken);
        }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }

    [RelayCommand]
    public async Task PrintAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (SelectedSale is null) throw new ArgumentException("اختر فاتورة للطباعة.");
            var customer = Customers.FirstOrDefault(x => x.Id == SelectedSale.CustomerId)?.Name ?? SelectedSale.CustomerId.ToString();
            var lines = await sales.ListLinesAsync(SelectedSale.Id, cancellationToken);
            var productsById = Products.ToDictionary(x => x.Id);
            var printLines = lines.Select(line => new SalesInvoicePrintLine(
                productsById.TryGetValue(line.ProductId, out var product) ? product.ArabicName : line.ProductId.ToString(),
                line.Quantity, line.UnitPrice, line.Discount, line.BonusQuantity)).ToList();
            var html = SalesInvoiceHtmlRenderer.Render(SelectedSale.Reference, customer, printLines);
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GenoCare", "invoices");
            Directory.CreateDirectory(directory);
            var safeReference = string.Concat(SelectedSale.Reference.Trim().Select(character =>
                Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));
            var path = Path.Combine(directory, $"{safeReference}-{SelectedSale.Id:N}.html");
            await File.WriteAllTextAsync(path, html, cancellationToken);
            ErrorMessage = $"تم حفظ الفاتورة للطباعة: {path}";
        }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }

    [RelayCommand]
    public async Task ReturnAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (SelectedSale is null) throw new ArgumentException("اختر فاتورة مرتجع.");
            if (!Guid.TryParse(ReturnLineIdText, out var lineId) || !Guid.TryParse(ReturnBatchIdText, out var batchId) || !int.TryParse(ReturnQuantityText, out var quantity))
                throw new ArgumentException("أدخل معرف السطر والتشغيلة والكمية بشكل صحيح.");
            await sales.ReturnAsync(SalesReturn.Create(SelectedSale.Id, lineId, quantity, ReturnReference), batchId, cancellationToken);
            ErrorMessage = "تم تسجيل المرتجع وإعادة الكمية إلى المخزون.";
            await LoadAsync(cancellationToken);
        }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }
}

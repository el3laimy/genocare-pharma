using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenoCare.Application.Catalog;

namespace GenoCare.Desktop.ViewModels;

public partial class CatalogTransferPageViewModel(IProductCatalogStore catalog) : ObservableObject
{
    [ObservableProperty] public partial string ImportPath { get; set; } = string.Empty;
    [ObservableProperty] public partial string ExportPath { get; set; } = string.Empty;
    [ObservableProperty] public partial string StatusMessage { get; set; } = string.Empty;

    [RelayCommand]
    private async Task ImportAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(ImportPath)) throw new ArgumentException("أدخل مسار ملف CSV.");
            var csv = await File.ReadAllTextAsync(ImportPath);
            var result = await CatalogImportUseCases.ApplyAsync(csv, catalog);
            StatusMessage = $"تم استيراد {result.Products.Count} صنف بنجاح.";
        }
        catch (Exception exception) { StatusMessage = exception.Message; }
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(ExportPath)) throw new ArgumentException("أدخل مسار ملف CSV.");
            var products = await catalog.SearchAsync(string.Empty);
            await File.WriteAllTextAsync(ExportPath, CatalogImportUseCases.ExportCsv(products));
            StatusMessage = $"تم تصدير {products.Count} صنف بنجاح.";
        }
        catch (Exception exception) { StatusMessage = exception.Message; }
    }
}

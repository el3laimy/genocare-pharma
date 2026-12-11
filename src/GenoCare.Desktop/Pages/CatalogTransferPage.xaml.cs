using Microsoft.UI.Xaml.Controls;
using GenoCare.Desktop.ViewModels;

namespace GenoCare.Desktop.Pages;

public sealed partial class CatalogTransferPage : Page
{
    public CatalogTransferPage() => InitializeComponent();

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is CatalogTransferPageViewModel vm) DataContext = vm;
    }
}

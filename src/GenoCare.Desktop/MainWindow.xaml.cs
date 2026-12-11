using Microsoft.UI.Xaml;
using GenoCare.Desktop.Pages;
using GenoCare.Desktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace GenoCare.Desktop;

public sealed partial class MainWindow : Window
{
    private bool _startupFailure;
    private bool _navigationInitialized;

    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(string startupError) : this()
    {
        _startupFailure = true;
        NavigationShell.Visibility = Visibility.Collapsed;
        StartupErrorText.Text = startupError;
        StartupErrorPanel.Visibility = Visibility.Visible;
    }

    private void NavigationShell_Loaded(object sender, RoutedEventArgs e)
    {
        if (_startupFailure || _navigationInitialized) return;
        _navigationInitialized = true;
        NavigationShell.SelectedItem = NavigationShell.MenuItems[0];
    }

    private void NavigationShell_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item) return;
        if (item.Tag?.ToString() == "Products")
            ContentFrame.Navigate(typeof(ProductPage), App.Services.GetRequiredService<ProductPageViewModel>());
        else if (item.Tag?.ToString() == "Batches")
            ContentFrame.Navigate(typeof(BatchPage), App.Services.GetRequiredService<BatchPageViewModel>());
        else if (item.Tag?.ToString() == "Parties")
            ContentFrame.Navigate(typeof(PartyPage), App.Services.GetRequiredService<PartyPageViewModel>());
        else if (item.Tag?.ToString() == "Purchases")
            ContentFrame.Navigate(typeof(PurchasePage), App.Services.GetRequiredService<PurchasePageViewModel>());
        else if (item.Tag?.ToString() == "Sales")
            ContentFrame.Navigate(typeof(SalesPage), App.Services.GetRequiredService<SalesPageViewModel>());
        else if (item.Tag?.ToString() == "Payments")
            ContentFrame.Navigate(typeof(PaymentPage), App.Services.GetRequiredService<PaymentPageViewModel>());
        else if (item.Tag?.ToString() == "Deliveries")
            ContentFrame.Navigate(typeof(DeliveryPage), App.Services.GetRequiredService<DeliveryPageViewModel>());
        else if (item.Tag?.ToString() == "Reports")
            ContentFrame.Navigate(typeof(ReportPage), App.Services.GetRequiredService<ReportPageViewModel>());
        else if (item.Tag?.ToString() == "CatalogTransfer")
            ContentFrame.Navigate(typeof(CatalogTransferPage), App.Services.GetRequiredService<CatalogTransferPageViewModel>());
    }
}

using GenoCare.Desktop.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
namespace GenoCare.Desktop.Pages;
public sealed partial class SalesPage : Page
{
    public SalesPage() => InitializeComponent();
    protected override async void OnNavigatedTo(NavigationEventArgs e) { if (e.Parameter is SalesPageViewModel viewModel) { DataContext = viewModel; await viewModel.LoadAsync(); } }
}

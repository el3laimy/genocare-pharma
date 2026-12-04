using Microsoft.UI.Xaml.Controls;
using GenoCare.Desktop.ViewModels;
namespace GenoCare.Desktop.Pages;
public sealed partial class DeliveryPage : Page
{ public DeliveryPage() { InitializeComponent(); } protected override async void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e) { base.OnNavigatedTo(e); if (e.Parameter is DeliveryPageViewModel vm) { DataContext = vm; await vm.LoadAsync(); } } }

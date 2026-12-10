using Microsoft.UI.Xaml.Controls;
using GenoCare.Desktop.ViewModels;

namespace GenoCare.Desktop.Pages;

public sealed partial class ReportPage : Page
{
    public ReportPage() => InitializeComponent();

    protected override async void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is ReportPageViewModel vm)
        {
            DataContext = vm;
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}

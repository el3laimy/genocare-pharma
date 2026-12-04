using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenoCare.Domain.Parties;
using GenoCare.Infrastructure.Persistence;
using System.Collections.ObjectModel;
using System.Globalization;

namespace GenoCare.Desktop.ViewModels;

public partial class PaymentPageViewModel(PaymentPersistence payments, PartyPersistence parties) : ObservableObject
{
    public ObservableCollection<PartyRecord> Customers { get; } = [];
    [ObservableProperty] public partial PartyRecord? SelectedCustomer { get; set; }
    [ObservableProperty] public partial string AmountText { get; set; } = "0";
    [ObservableProperty] public partial string Reference { get; set; } = string.Empty;
    [ObservableProperty] public partial string BalanceText { get; set; } = "0";
    [ObservableProperty] public partial string? ErrorMessage { get; set; }
    [RelayCommand] public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try { ErrorMessage = null; Customers.Clear(); foreach (var customer in await parties.ListAsync(PartyKind.Customer, cancellationToken)) Customers.Add(customer); await RefreshBalanceAsync(cancellationToken); }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }
    partial void OnSelectedCustomerChanged(PartyRecord? value) => _ = RefreshBalanceAsync();
    private async Task RefreshBalanceAsync(CancellationToken cancellationToken = default)
    { if (SelectedCustomer is not null) BalanceText = (await payments.GetCustomerBalanceAsync(SelectedCustomer.Id, cancellationToken)).ToString("0.##", CultureInfo.InvariantCulture); }
    [RelayCommand] public async Task AddAsync(CancellationToken cancellationToken = default)
    {
        try { if (SelectedCustomer is null || !decimal.TryParse(AmountText, out var amount)) throw new ArgumentException("اختر العميل وأدخل مبلغًا صحيحًا."); await payments.AddAsync(Payment.Create(SelectedCustomer.Id, amount, Reference, DateTimeOffset.UtcNow), cancellationToken); Reference = string.Empty; AmountText = "0"; await RefreshBalanceAsync(cancellationToken); }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }
}

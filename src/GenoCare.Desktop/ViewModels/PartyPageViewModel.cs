using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenoCare.Domain.Parties;
using GenoCare.Infrastructure.Persistence;
using System.Collections.ObjectModel;

namespace GenoCare.Desktop.ViewModels;

public partial class PartyPageViewModel(PartyPersistence parties) : ObservableObject
{
    public ObservableCollection<PartyRecord> Parties { get; } = [];
    [ObservableProperty] public partial PartyKind Kind { get; set; } = PartyKind.Supplier;
    [ObservableProperty] public partial string? ErrorMessage { get; set; }
    [ObservableProperty] public partial string Name { get; set; } = string.Empty;
    [ObservableProperty] public partial string Phone { get; set; } = string.Empty;
    [ObservableProperty] public partial string OpeningBalanceText { get; set; } = "0";
    [RelayCommand]
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try { ErrorMessage = null; Parties.Clear(); foreach (var party in await parties.ListAsync(Kind, cancellationToken)) Parties.Add(party); }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }

    [RelayCommand]
    public async Task AddAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (!decimal.TryParse(OpeningBalanceText, out var openingBalance)) throw new ArgumentException("أدخل رصيدًا افتتاحيًا صحيحًا.");
            await parties.AddAsync(Party.Create(Kind, Name, string.IsNullOrWhiteSpace(Phone) ? null : Phone, openingBalance), cancellationToken);
            Name = string.Empty; Phone = string.Empty; OpeningBalanceText = "0";
            await LoadAsync(cancellationToken);
        }
        catch (Exception exception) { ErrorMessage = exception.Message; }
    }
}

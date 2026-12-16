using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Threading;
using СистемаУправленияАрендойИгровыхАккаунтов.Models;
using СистемаУправленияАрендойИгровыхАккаунтов.Services;
using СистемаУправленияАрендойИгровыхАккаунтов.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace СистемаУправленияАрендойИгровыхАккаунтов.ViewModels;

public sealed record GameFilter(string? Game)
{
    public string Label => Game ?? "Все игры";
}

public partial class MainViewModel(RentalService service, RentalDialogs dialogs) : ObservableObject
{
    private static readonly GameFilter AllGames = new(null);
    private const string AllStatuses = "Все статусы";
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private List<AccountRow> rows = [];
    private string appliedName = "";
    private string? appliedGame;
    private string? appliedStatus;

    public ObservableCollection<AccountRow> Accounts { get; } = [];
    [ObservableProperty] private IReadOnlyList<AccountRow> activeRentals = [];
    [ObservableProperty] private IReadOnlyList<GameFilter> filterGames = [AllGames];
    [ObservableProperty] private IReadOnlyList<string> rentalGames = [];
    [ObservableProperty] private IReadOnlyList<AccountRow> availableAccounts = [];
    [ObservableProperty] private string? filterName;
    [ObservableProperty] private GameFilter? filterGame = AllGames;
    [ObservableProperty] private string? filterStatus = AllStatuses;
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditAccountCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteAccountCommand))]
    private AccountRow? selectedAccount;
    [ObservableProperty] private string? rentalGame;
    [ObservableProperty] private AccountRow? rentalAccount;
    [ObservableProperty] private string? rentalHours;
    [ObservableProperty] private string rentalTotal = "—";
    [ObservableProperty] private string rentalMessage = "";
    [ObservableProperty] private Rental? rentalReceipt;
    [ObservableProperty] private int totalAccounts;
    [ObservableProperty] private int busyAccounts;
    [ObservableProperty] private int freeAccounts;
    [ObservableProperty] private bool ready;

    public string[] FilterStatuses { get; } = [AllStatuses, AccountRow.Free, AccountRow.Busy, AccountRow.Expired];
    public DateTime HistoryDate { get; } = DateTime.Today;
    public string ReceiptName => RentalReceipt?.AccountName ?? "—";
    public string ReceiptLogin => RentalReceipt?.Account.Login ?? "—";
    public string ReceiptPassword => RentalReceipt?.Account.Password ?? "—";
    public string ReceiptEnd => RentalReceipt?.EndsAtUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm") ?? "—";

    public void Load()
    {
        service.Initialize();
        Reload();
        Ready = true;
        AddAccountCommand.NotifyCanExecuteChanged();
        SearchCommand.NotifyCanExecuteChanged();
        // Один отсчёт обновляет одни и те же строки на главной и в каталоге.
        timer.Tick += OnTimerTick;
        timer.Start();
    }

    public void Stop()
    {
        timer.Stop();
        timer.Tick -= OnTimerTick;
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        var changed = false;
        var now = service.NowUtc;
        foreach (var row in ActiveRentals)
        {
            var previous = row.Status;
            row.UpdateTime(now);
            changed |= previous != row.Status;
        }

        if (changed && appliedStatus is not null)
            ApplyFilter();
    }

    private void Reload()
    {
        var snapshot = service.Load();
        var byAccount = snapshot.ActiveRentals.ToDictionary(r => r.AccountId);
        var now = service.NowUtc;
        rows = snapshot.Accounts.Select(account =>
        {
            var row = new AccountRow(account, byAccount.GetValueOrDefault(account.Id));
            row.UpdateTime(now);
            return row;
        }).ToList();
        ActiveRentals = rows.Where(row => row.Rental is not null).OrderBy(row => row.EndsAt).ToList();
        TotalAccounts = rows.Count;
        BusyAccounts = ActiveRentals.Count;
        FreeAccounts = TotalAccounts - BusyAccounts;

        var oldFilterGame = FilterGame;
        var oldRentalGame = RentalGame;
        var oldRentalAccount = RentalAccount?.Id;
        var games = rows.Select(a => a.Game).Distinct().Order().ToList();
        FilterGames = [AllGames, .. games.Select(game => new GameFilter(game))];
        FilterGame = oldFilterGame is not null && FilterGames.Contains(oldFilterGame) ? oldFilterGame : AllGames;
        if (appliedGame is not null && !games.Contains(appliedGame))
            appliedGame = null;
        RentalGames = games;
        RentalGame = oldRentalGame is not null && games.Contains(oldRentalGame) ? oldRentalGame : null;
        ApplyFilter();
        UpdateAvailable(oldRentalAccount);
    }

    [RelayCommand(CanExecute = nameof(Ready))]
    private void Search()
    {
        appliedName = FilterName?.Trim() ?? "";
        appliedGame = FilterGame?.Game;
        appliedStatus = FilterStatus == AllStatuses ? null : FilterStatus;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var selectedId = SelectedAccount?.Id;
        Accounts.Clear();
        foreach (var row in rows.Where(row => row.Name.Contains(appliedName, StringComparison.CurrentCultureIgnoreCase)
                     && (appliedGame is null || row.Game == appliedGame)
                     && (appliedStatus is null || row.Status == appliedStatus)))
            Accounts.Add(row);

        SelectedAccount = Accounts.FirstOrDefault(row => row.Id == selectedId);
    }

    [RelayCommand(CanExecute = nameof(Ready))]
    private void AddAccount() => ChangeAccount(null);

    private bool CanEditAccount() => Ready && SelectedAccount is not null;
    private bool CanDeleteAccount() => Ready && SelectedAccount is { Rental: null };

    [RelayCommand(CanExecute = nameof(CanEditAccount))]
    private void EditAccount() => ChangeAccount(SelectedAccount?.Account);

    private void ChangeAccount(Account? account)
    {
        var input = dialogs.EditAccount(account);
        if (input is not null)
            Run(() => { service.SaveAccount(input); Reload(); });
    }

    [RelayCommand(CanExecute = nameof(CanDeleteAccount))]
    private void DeleteAccount()
    {
        if (SelectedAccount is { } row && dialogs.Confirm($"Удалить аккаунт «{row.Name}»?", "Удаление аккаунта"))
            Run(() => { service.DeleteAccount(row.Id); Reload(); });
    }

    partial void OnRentalGameChanged(string? value) => UpdateAvailable();
    partial void OnRentalAccountChanged(AccountRow? value) => UpdatePrice();
    partial void OnRentalHoursChanged(string? value) => UpdatePrice();

    partial void OnRentalReceiptChanged(Rental? value)
    {
        OnPropertyChanged(nameof(ReceiptName));
        OnPropertyChanged(nameof(ReceiptLogin));
        OnPropertyChanged(nameof(ReceiptPassword));
        OnPropertyChanged(nameof(ReceiptEnd));
    }

    private void UpdateAvailable(int? selectedId = null)
    {
        AvailableAccounts = rows.Where(row => row.Rental is null && row.Game == RentalGame).ToList();
        RentalAccount = AvailableAccounts.FirstOrDefault(row => row.Id == selectedId);
        UpdatePrice();
    }

    private static bool ParseHours(string? text, out int hours) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out hours) && hours > 0;

    private void UpdatePrice()
    {
        RentalTotal = "—";
        RentalMessage = "";
        if (RentalGame is not null && AvailableAccounts.Count == 0)
            RentalMessage = "Для этой игры нет свободных аккаунтов.";
        else if (RentalAccount is not null && ParseHours(RentalHours, out var hours))
        {
            try
            {
                RentalTotal = $"{RentalService.CalculatePrice(RentalAccount.HourlyPrice, hours):N2} ₽";
            }
            catch (InvalidOperationException ex)
            {
                RentalMessage = ex.Message;
            }
        }
        else if (!string.IsNullOrWhiteSpace(RentalHours) && !ParseHours(RentalHours, out _))
            RentalMessage = "Введите положительное целое количество часов.";

        StartRentalCommand.NotifyCanExecuteChanged();
    }

    private bool CanStartRental() => Ready && RentalAccount is not null && RentalTotal != "—";

    [RelayCommand(CanExecute = nameof(CanStartRental))]
    private void StartRental()
    {
        if (RentalAccount is not { } account || !ParseHours(RentalHours, out var hours))
            return;

        Run(() =>
        {
            RentalReceipt = service.StartRental(account.Id, hours);
            RentalHours = "";
            Reload();
        });
    }

    private void Run(Action operation)
    {
        try
        {
            operation();
        }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException or SqliteException or ArgumentOutOfRangeException)
        {
            dialogs.Error(ex is DbUpdateException or SqliteException
                ? $"Не удалось сохранить или прочитать данные SQLite.\n\n{ex.GetBaseException().Message}"
                : ex.Message);
        }
    }
}

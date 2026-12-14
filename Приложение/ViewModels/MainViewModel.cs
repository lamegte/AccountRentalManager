using СистемаУправленияАрендойИгровыхАккаунтов.Data;
using СистемаУправленияАрендойИгровыхАккаунтов.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;

namespace СистемаУправленияАрендойИгровыхАккаунтов.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty] private IReadOnlyList<Account> accounts = [];
    [ObservableProperty] private IReadOnlyList<string> filterGames = ["Все игры"];
    [ObservableProperty] private int totalAccounts;
    [ObservableProperty] private int busyAccounts;
    [ObservableProperty] private int freeAccounts;
    public string[] FilterStatuses { get; } = ["Все статусы", "Свободен", "Занят", "Ожидает завершения"];
    public DateTime HistoryDate { get; } = DateTime.Today;

    public void Load(string databasePath)
    {
        using var db = new AppDbContext(databasePath);
        db.Database.EnsureCreated();
        Accounts = db.Accounts.AsNoTracking().Where(a => !a.IsDeleted).OrderBy(a => a.Id).ToList();
        FilterGames = ["Все игры", .. Accounts.Select(a => a.Game).Distinct().Order()];
        TotalAccounts = Accounts.Count;
        FreeAccounts = Accounts.Count;
    }
}

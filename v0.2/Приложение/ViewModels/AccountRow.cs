using СистемаУправленияАрендойИгровыхАккаунтов.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace СистемаУправленияАрендойИгровыхАккаунтов.ViewModels;

public partial class AccountRow(Account account, Rental? rental) : ObservableObject
{
    public const string Free = "Свободен";
    public const string Busy = "Занят";
    public const string Expired = "Ожидает завершения";

    public Account Account { get; } = account;
    public Rental? Rental { get; } = rental;
    public int Id => Account.Id;
    public string Name => Account.Name;
    public string Game => Account.Game;
    public string Login => Account.Login;
    public string Password => Account.Password;
    public decimal HourlyPrice => Account.HourlyPrice;
    public DateTime? EndsAt => Rental?.EndsAtUtc.ToLocalTime();

    [ObservableProperty] private string status = Free;
    [ObservableProperty] private string remaining = "—";

    public void UpdateTime(DateTime nowUtc)
    {
        if (Rental is null)
            return;

        var seconds = (long)Math.Ceiling(Math.Max(0, (Rental.EndsAtUtc - nowUtc).TotalSeconds));
        Status = seconds == 0 ? Expired : Busy;
        Remaining = $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}";
    }
}

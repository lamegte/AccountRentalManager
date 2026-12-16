using СистемаУправленияАрендойИгровыхАккаунтов.Data;
using СистемаУправленияАрендойИгровыхАккаунтов.Models;
using Microsoft.EntityFrameworkCore;

namespace СистемаУправленияАрендойИгровыхАккаунтов.Services;

public sealed class RentalService(string databasePath, TimeProvider? clock = null)
{
    private readonly TimeProvider time = clock ?? TimeProvider.System;
    public DateTime NowUtc => time.GetUtcNow().UtcDateTime;

    public void Initialize()
    {
        using var db = new AppDbContext(databasePath);
        db.Database.EnsureCreated();
    }

    public (List<Account> Accounts, List<Rental> ActiveRentals) Load()
    {
        using var db = new AppDbContext(databasePath);
        using var transaction = db.Database.BeginTransaction();
        var accounts = db.Accounts.AsNoTracking().Where(a => !a.IsDeleted).OrderBy(a => a.Id).ToList();
        var active = db.Rentals.AsNoTracking().Include(r => r.Account)
            .Where(r => r.CompletedAtUtc == null).OrderBy(r => r.EndsAtUtc).ToList();
        transaction.Commit();
        return (accounts, active);
    }

    public void SaveAccount(Account input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Game) ||
            string.IsNullOrWhiteSpace(input.Login) || string.IsNullOrWhiteSpace(input.Password))
            throw new InvalidOperationException("Заполните название, игру, логин и пароль.");

        if (input.HourlyPrice <= 0 || decimal.Round(input.HourlyPrice, 2) != input.HourlyPrice)
            throw new InvalidOperationException("Укажите положительную цену с точностью до копеек.");

        using var db = new AppDbContext(databasePath);
        using var transaction = db.Database.BeginTransaction();
        var account = input.Id == 0 ? new Account() : FindAccount(db, input.Id);
        var game = input.Game.Trim();
        account.Name = input.Name.Trim();
        account.Game = db.Accounts.Where(a => !a.IsDeleted).Select(a => a.Game).Distinct()
            .AsEnumerable().FirstOrDefault(name => string.Equals(name, game, StringComparison.OrdinalIgnoreCase)) ?? game;
        account.Login = input.Login.Trim();
        account.Password = input.Password;
        account.HourlyPrice = input.HourlyPrice;
        account.Description = input.Description.Trim();
        if (account.Id == 0)
            db.Accounts.Add(account);
        db.SaveChanges();
        transaction.Commit();
    }

    public void DeleteAccount(int accountId)
    {
        using var db = new AppDbContext(databasePath);
        using var transaction = db.Database.BeginTransaction();
        var account = FindAccount(db, accountId);
        if (db.Rentals.Any(r => r.AccountId == accountId && r.CompletedAtUtc == null))
            throw new InvalidOperationException("Сначала завершите текущую аренду аккаунта.");
        account.IsDeleted = true;
        db.SaveChanges();
        transaction.Commit();
    }

    public Rental StartRental(int accountId, int hours)
    {
        using var db = new AppDbContext(databasePath);
        using var transaction = db.Database.BeginTransaction();
        var account = FindAccount(db, accountId);
        // Проверка в транзакции и уникальный индекс защищают аккаунт от двойной аренды.
        if (db.Rentals.Any(r => r.AccountId == accountId && r.CompletedAtUtc == null))
            throw new InvalidOperationException("Аккаунт уже занят. Выберите другой аккаунт.");

        var now = NowUtc;
        var rental = new Rental
        {
            Account = account, AccountName = account.Name, Game = account.Game,
            StartedAtUtc = now, EndsAtUtc = now.AddHours(hours),
            HourlyPrice = account.HourlyPrice, TotalPrice = CalculatePrice(account.HourlyPrice, hours)
        };
        db.RentalEvents.Add(new RentalEvent
        {
            Rental = rental, EventType = RentalEventType.Created, OccurredAtUtc = now,
            Details = $"Оформлено на {hours} ч, стоимость {rental.TotalPrice:N2} ₽."
        });
        db.SaveChanges();
        transaction.Commit();
        return rental;
    }

    public static decimal CalculatePrice(decimal hourlyPrice, int hours)
    {
        if (hours <= 0)
            throw new InvalidOperationException("Укажите положительное целое количество часов.");

        try
        {
            return hourlyPrice * hours;
        }
        catch (OverflowException)
        {
            throw new InvalidOperationException("Итоговая стоимость слишком велика.");
        }
    }

    private static Account FindAccount(AppDbContext db, int id) =>
        db.Accounts.SingleOrDefault(a => a.Id == id && !a.IsDeleted)
        ?? throw new InvalidOperationException("Аккаунт больше недоступен.");
}

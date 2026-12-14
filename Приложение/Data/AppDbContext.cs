using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using СистемаУправленияАрендойИгровыхАккаунтов.Models;

namespace СистемаУправленияАрендойИгровыхАккаунтов.Data;

public sealed class AppDbContext(string databasePath) : DbContext
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Rental> Rentals => Set<Rental>();
    public DbSet<RentalEvent> RentalEvents => Set<RentalEvent>();

    public static string DefaultPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var folder = Path.Combine(appData, "Система управления арендой игровых аккаунтов", "v0.1");
        var databasePath = Path.Combine(folder, "accounts.db");
        var previousPath = Path.Combine(appData, "AccountRentalManager", "v0.1", "accounts.db");

        // После переименования продолжаем работать с существующей базой этой версии.
        if (!File.Exists(databasePath) && File.Exists(previousPath))
            return previousPath;

        Directory.CreateDirectory(folder);
        return databasePath;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        // SQLite открывает локальный файл, сервер базы данных не требуется.
        var connection = new SqliteConnectionStringBuilder { DataSource = databasePath, ForeignKeys = true };
        options.UseSqlite(connection.ToString());
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        var utc = new ValueConverter<DateTime, long>(v => v.Ticks, v => new DateTime(v, DateTimeKind.Utc));
        model.Entity<Rental>().Property(r => r.StartedAtUtc).HasConversion(utc);
        model.Entity<Rental>().Property(r => r.EndsAtUtc).HasConversion(utc);
        model.Entity<Rental>().Property(r => r.CompletedAtUtc).HasConversion(utc);
        model.Entity<RentalEvent>().Property(e => e.OccurredAtUtc).HasConversion(utc);

        // Незавершённая аренда резервирует аккаунт даже после истечения срока.
        model.Entity<Rental>().HasIndex(r => r.AccountId).IsUnique().HasFilter("\"CompletedAtUtc\" IS NULL");
        model.Entity<Rental>().HasOne(r => r.Account).WithMany().HasForeignKey(r => r.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<RentalEvent>().HasOne(e => e.Rental).WithMany().HasForeignKey(e => e.RentalId)
            .OnDelete(DeleteBehavior.Restrict);

        model.Entity<Account>().HasData(
            Demo(1, "VALORANT", "Demo123", 100), Demo(2, "CS2", "Demo456", 80),
            Demo(3, "CS2", "Demo789", 80), Demo(4, "VALORANT", "Demo321", 100),
            Demo(5, "Dota 2", "Demo555", 60));
    }

    private static Account Demo(int id, string game, string password, decimal price) => new()
    {
        Id = id, Name = $"Account {id:00}", Game = game, Login = $"demo{id:00}",
        Password = password, HourlyPrice = price, Description = "Демонстрационная запись"
    };
}

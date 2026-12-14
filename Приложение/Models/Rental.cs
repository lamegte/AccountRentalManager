namespace СистемаУправленияАрендойИгровыхАккаунтов.Models;

public sealed class Rental
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public string AccountName { get; set; } = "";
    public string Game { get; set; } = "";
    public DateTime StartedAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public decimal HourlyPrice { get; set; }
    public decimal TotalPrice { get; set; }
}

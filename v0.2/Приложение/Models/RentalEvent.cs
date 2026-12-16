namespace СистемаУправленияАрендойИгровыхАккаунтов.Models;

public enum RentalEventType { Created, Extended, Expired, Completed }

public sealed class RentalEvent
{
    public int Id { get; set; }
    public int RentalId { get; set; }
    public Rental Rental { get; set; } = null!;
    public RentalEventType EventType { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public string Details { get; set; } = "";
}

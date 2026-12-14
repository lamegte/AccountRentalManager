namespace СистемаУправленияАрендойИгровыхАккаунтов.Models;

public sealed class Account
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Game { get; set; } = "";
    public string Login { get; set; } = "";
    public string Password { get; set; } = "";
    public decimal HourlyPrice { get; set; }
    public string Description { get; set; } = "";
    public bool IsDeleted { get; set; }
}

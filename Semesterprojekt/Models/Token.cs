namespace Mrp.Server.Models;

public class Token
{
    public string Value { get; set; } = default!;
    public int UserId { get; set; }
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
}

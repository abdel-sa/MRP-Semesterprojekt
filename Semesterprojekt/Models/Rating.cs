namespace Mrp.Server.Models;

public class Rating
{
    public int Id { get; set; }
    public int MediaId { get; set; }
    public int UserId { get; set; }

    public int Stars { get; set; }                // 1..5
    public string? Comment { get; set; }
    public bool IsConfirmed { get; set; }

    public HashSet<int> LikedBy { get; } = new(); // User-IDs, die geliked haben

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

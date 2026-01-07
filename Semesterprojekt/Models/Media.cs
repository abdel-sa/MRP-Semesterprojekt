namespace Mrp.Server.Models;

public class Media
{
    public int Id { get; set; }
    public int CreatorUserId { get; set; }
    public string Title { get; set; } = default!;
    public string Description { get; set; } = default!;
    public string MediaType { get; set; } = default!; 
    public int ReleaseYear { get; set; }
    public int AgeRestriction { get; set; }
    public List<string> Genres { get; set; } = new();
    public double Score { get; set; } = 0.0; // Platzhalter weil noch nicht implementiert
}

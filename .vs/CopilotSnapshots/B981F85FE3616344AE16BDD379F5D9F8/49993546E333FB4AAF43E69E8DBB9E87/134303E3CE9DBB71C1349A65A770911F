using System.Net;
using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Mrp.Server.Controllers;

public static class RecommendationController
{
    // Gibt personalisierte Medien-Empfehlungen basierend auf Benutzer-Präferenzen
    public static async Task GetAsync(HttpListenerContext ctx, IMrpRepository store, User user)
    {
        // IDs aller vom Benutzer bewerteten Medien sammeln
        var ratedMediaIds = store.Ratings
            .Where(r => r.UserId == user.Id)
            .Select(r => r.MediaId)
            .Distinct()
            .ToList();

        // Lieblingsgenre des Benutzers bestimmen
        string? favGenre = null;
        if (ratedMediaIds.Any())
        {
            // Zähle Vorkommen aller Genres in den bewerteten Medien
            favGenre = store.Media
                .Where(m => ratedMediaIds.Contains(m.Id)) // Nur bewertete Medien
                .SelectMany(m => m.Genres ?? new List<string>()) // Genre-Liste jeder Medien entnehmen
                .GroupBy(g => g, StringComparer.OrdinalIgnoreCase) // Nach Genre gruppieren
                .OrderByDescending(g => g.Count()) // Häufigkeit absteigend sortieren
                .Select(g => g.Key)
                .FirstOrDefault(); // Das häufigste Genre (Lieblingsgenre) auswählen
        }

        IEnumerable<Media> recs;
        
        if (!string.IsNullOrWhiteSpace(favGenre))
        {
            // Top 5 Medien aus dem Lieblingsgenre empfehlen, die noch nicht bewertet wurden
            recs = store.Media
                .Where(m => (m.Genres ?? new List<string>()).Contains(favGenre, StringComparer.OrdinalIgnoreCase) // Nach Lieblingsgenre filtern
                         && !ratedMediaIds.Contains(m.Id)) // Bereits bewertete Medien ausschließen
                .OrderByDescending(m => m.Score) // Nach Bewertung (Score) absteigend sortieren
                .Take(5); // Nur die Top 5 Empfehlungen zurückgeben
        }
        else
        {
            // Falls kein Lieblingsgenre vorhanden ist: Top 5 Medien nach Score empfehlen
            recs = store.Media
                .OrderByDescending(m => m.Score)
                .Take(5);
        }

        // Empfehlungen und das ermittelte Lieblingsgenre zurückgeben
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, new
        {
            favoriteGenre = favGenre ?? "unknown", // Genre oder "unknown" wenn keine Bewertungen vorhanden sind
            recommendations = recs.Select(m => new
            {
                id = m.Id,
                title = m.Title,
                genres = m.Genres ?? new List<string>(),
                score = m.Score
            })
        });
    }
}

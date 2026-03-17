using System.Net;
using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Mrp.Server.Controllers;

public static class RecommendationController
{
    /// <summary>
    /// Gibt personalisierte Medien-Empfehlungen basierend auf dem Lieblingsgenre des Benutzers.
    /// Analysiert alle Bewertungen des Benutzers, bestimmt das häufigste Genre,
    /// und empfiehlt bis zu 5 unbewertete Medien mit hohem Score aus diesem Genre.
    /// </summary>
    public static async Task GetAsync(HttpListenerContext ctx, IMrpRepository store, User user)
    {
        // IDs aller vom User bewerteten Medien
        var ratedMediaIds = store.Ratings
            .Where(r => r.UserId == user.Id)
            .Select(r => r.MediaId)
            .Distinct()
            .ToList();

        // Lieblingsgenre aus den bewerteten Medien ableiten
        string? favGenre = null;
        if (ratedMediaIds.Any())
        {
            favGenre = store.Media
                .Where(m => ratedMediaIds.Contains(m.Id))
                .SelectMany(m => m.Genres ?? new List<string>())
                .GroupBy(g => g, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefault();
        }

        IEnumerable<Media> recs;
        if (!string.IsNullOrWhiteSpace(favGenre))
        {
            recs = store.Media
                .Where(m => (m.Genres ?? new List<string>()).Contains(favGenre, StringComparer.OrdinalIgnoreCase)
                         && !ratedMediaIds.Contains(m.Id))
                .OrderByDescending(m => m.Score)
                .Take(5);
        }
        else
        {
            recs = store.Media
                .OrderByDescending(m => m.Score)
                .Take(5);
        }

        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, new
        {
            favoriteGenre = favGenre ?? "unknown",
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

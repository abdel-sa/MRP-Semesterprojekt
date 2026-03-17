using System.Net;
using Mrp.Server.Storage;

namespace Mrp.Server.Controllers;

public static class LeaderboardController
{
    // Ruft die Top 10 Medien oder Benutzer ab basierend auf dem type-Parameter
    public static async Task GetAsync(HttpListenerContext ctx, IMrpRepository store, string? type)
    {
        type = (type ?? "users").ToLowerInvariant(); // Standard auf "users" wenn nicht angegeben

        if (type == "media")
        {
            // Top 10 Medien nach Score, Anzahl Ratings und Titel sortieren
            var topMedia = store.Media
                .Select(m => new
                {
                    id = m.Id,
                    title = m.Title,
                    score = m.Score,
                    ratings = store.Ratings.Count(r => r.MediaId == m.Id), // Zähle alle Bewertungen für dieses Medium
                    genres = m.Genres ?? new List<string>()
                })
                .OrderByDescending(x => x.score) // Höchster Score zuerst
                .ThenByDescending(x => x.ratings) // Bei gleichem Score: mehr Ratings zuerst
                .ThenBy(x => x.title) // Bei gleicher Anzahl: alphabetisch nach Titel
                .Take(10) // Nur Top 10
                .ToList();

            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, new { type = "media", items = topMedia });
            return;
        }
        else
        {
            // Top 10 Benutzer nach erhaltenen Likes sortieren
            var topUsers = store.Users
                .Select(u =>
                {
                    var ur = store.Ratings.Where(r => r.UserId == u.Id).ToList(); // Alle Bewertungen dieses Benutzers
                    var likes = ur.Sum(r => r.LikedBy.Count); // Summe aller Likes auf seinen Bewertungen
                    var count = ur.Count; // Anzahl seiner Bewertungen
                    var avg = count > 0 ? Math.Round(ur.Average(r => r.Stars), 2) : 0.0; // Durchschnittliche Sterne
                    return new
                    {
                        id = u.Id,
                        username = u.Username,
                        ratingsCount = count,
                        avgStarsGiven = avg, // Durchschnitt seiner vergebenen Sterne
                        likesReceived = likes // Gesamt-Likes auf seinen Bewertungen
                    };
                })
                .OrderByDescending(x => x.likesReceived) // Meiste Likes zuerst
                .ThenByDescending(x => x.ratingsCount) // Bei gleichen Likes: mehr Bewertungen zuerst
                .ThenBy(x => x.username) // Bei gleicher Anzahl: alphabetisch nach Name
                .Take(10) // Nur Top 10
                .ToList();

            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, new { type = "users", items = topUsers });
            return;
        }
    }
}

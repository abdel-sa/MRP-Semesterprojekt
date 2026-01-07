using System.Net;
using Mrp.Server.Storage;

namespace Mrp.Server.Controllers;

public static class LeaderboardController
{
    /// <summary>
    /// Ruft die Top 10 Medien oder Benutzer basierend auf Bewertungen ab.
    /// - Für type="media": sortiert nach Score, Anzahl Ratings und Titel
    /// - Für type="users": sortiert nach erhaltenen Likes, Anzahl Bewertungen und Benutzername
    /// </summary>
    public static async Task GetAsync(HttpListenerContext ctx, IMrpRepository store, string? type)
    {
        type = (type ?? "users").ToLowerInvariant();

        if (type == "media")
        {
            var topMedia = store.Media
                .Select(m => new
                {
                    id = m.Id,
                    title = m.Title,
                    score = m.Score,
                    ratings = store.Ratings.Count(r => r.MediaId == m.Id),
                    genres = m.Genres ?? new List<string>()
                })
                .OrderByDescending(x => x.score)
                .ThenByDescending(x => x.ratings)
                .ThenBy(x => x.title)
                .Take(10)
                .ToList();

            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, new { type = "media", items = topMedia });
            return;
        }
        else
        {
            var topUsers = store.Users
                .Select(u =>
                {
                    var ur = store.Ratings.Where(r => r.UserId == u.Id).ToList();
                    var likes = ur.Sum(r => r.LikedBy.Count);
                    var count = ur.Count;
                    var avg = count > 0 ? Math.Round(ur.Average(r => r.Stars), 2) : 0.0;
                    return new
                    {
                        id = u.Id,
                        username = u.Username,
                        ratingsCount = count,
                        avgStarsGiven = avg,
                        likesReceived = likes
                    };
                })
                .OrderByDescending(x => x.likesReceived)
                .ThenByDescending(x => x.ratingsCount)
                .ThenBy(x => x.username)
                .Take(10)
                .ToList();

            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, new { type = "users", items = topUsers });
            return;
        }
    }
}

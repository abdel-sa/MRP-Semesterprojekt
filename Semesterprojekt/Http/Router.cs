using System.IO;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Semesterprojekt.Services;           
using Mrp.Server.Storage;                

namespace Mrp.Server.Http;

public class Router
{
    private readonly IMrpRepository _store;
    private readonly AuthService _auth;

    // Initialisiere Router mit Repository und AuthService
    public Router(IMrpRepository store, AuthService auth)
    {
        _store = store;
        _auth = auth;
    }

    // Verarbeitet alle HTTP-Anfragen und routet sie zu entsprechenden Controllern
    public async Task HandleAsync(HttpListenerContext ctx)
    {
        try
        {
            var req = ctx.Request;
            var res = ctx.Response;

            var path = req.Url!.AbsolutePath.TrimEnd('/');
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {req.HttpMethod} {path}"); // Logge Request

           
            // Health check - No authentication required
            if (req.HttpMethod == "GET" && path == "/health")
            {
                await WriteJsonAsync(ctx, 200, new { status = "ok", version = "1.0", app = "MRP - Media Rating Platform" });
                return;
            }

            // Public endpoints - Keine Authentifizierung erforderlich
            // ---------------------
            if (req.HttpMethod == "POST" && path == "/api/users/register")
            { await Controllers.AuthController.RegisterAsync(ctx, _store); return; }

            if (req.HttpMethod == "POST" && path == "/api/users/login")
            { await Controllers.AuthController.LoginAsync(ctx, _store); return; }

            // Protected (Bearer) - Validiere Bearer-Token
            // ---------------------
            var user = _auth.ValidateBearer(req.Headers["Authorization"]); // Validiere Bearer-Token aus Header
            if (user is null) // Token fehlt oder ungültig
            {
                await WriteJsonAsync(ctx, 401, new { error = "Missing or invalid bearer token" });
                return;
            }

            // --- Users ---
            var matchProfile = Regex.Match(path, @"^/api/users/(?<id>\d+)/profile$");
            if (req.HttpMethod == "GET" && matchProfile.Success)
            {
                var id = int.Parse(matchProfile.Groups["id"].Value);
                await Controllers.UsersController.GetProfileAsync(ctx, _store, id, user);
                return;
            }

            var matchFavoritesUser = Regex.Match(path, @"^/api/users/(?<id>\d+)/favorites$");
            if (req.HttpMethod == "GET" && matchFavoritesUser.Success)
            {
                var id = int.Parse(matchFavoritesUser.Groups["id"].Value);
                await Controllers.UsersController.GetFavoritesAsync(ctx, _store, id, user);
                return;
            }

            // Rating-History - Alle Bewertungen eines Benutzers
            var matchUserRatings = Regex.Match(path, @"^/api/users/(?<id>\d+)/ratings$");
            if (req.HttpMethod == "GET" && matchUserRatings.Success)
            {
                var id = int.Parse(matchUserRatings.Groups["id"].Value);
                await Controllers.RatingController.GetUserRatingsAsync(ctx, _store, id, user);
                return;
            }

            // --- Media collection ---
            if (req.HttpMethod == "POST" && path == "/api/media")
            { await Controllers.MediaController.CreateAsync(ctx, _store, user); return; } // Erstelle neues Medium

            if (req.HttpMethod == "GET" && path == "/api/media")
            { await Controllers.MediaController.SearchAsync(ctx, _store); return; } // Suche Medien mit Filtern

            // --- Media by id - CRUD Operationen für einzelne Medien ---
            var matchMediaId = Regex.Match(path, @"^/api/media/(?<id>\d+)$");
            if (matchMediaId.Success)
            {
                var id = int.Parse(matchMediaId.Groups["id"].Value);
                if (req.HttpMethod == "GET")
                { await Controllers.MediaController.GetByIdAsync(ctx, _store, id); return; } // Rufe Medium ab
                if (req.HttpMethod == "PUT")
                { await Controllers.MediaController.UpdateAsync(ctx, _store, id, user); return; } // Aktualisiere Medium
                if (req.HttpMethod == "DELETE")
                { await Controllers.MediaController.DeleteAsync(ctx, _store, id, user); return; } // Lösche Medium
            }

            // --- Favorites on media - Favoriten hinzufügen/entfernen ---
            var matchFav = Regex.Match(path, @"^/api/media/(?<id>\d+)/favorite$");
            if (matchFav.Success)
            {
                var id = int.Parse(matchFav.Groups["id"].Value);
                if (req.HttpMethod == "POST")
                { await Controllers.MediaController.FavoriteAsync(ctx, _store, id, user); return; } // Füge zu Favoriten hinzu
                if (req.HttpMethod == "DELETE")
                { await Controllers.MediaController.UnfavoriteAsync(ctx, _store, id, user); return; } // Entferne aus Favoriten
            }

            // --- Ratings - Bewertungs-Endpunkte ---
            // POST /api/media/{id}/rate - Bewertung erstellen/aktualisieren
            var matchRate = Regex.Match(path, @"^/api/media/(?<id>\d+)/rate$");
            if (req.HttpMethod == "POST" && matchRate.Success)
            {
                var id = int.Parse(matchRate.Groups["id"].Value);
                await Controllers.RatingController.RateAsync(ctx, _store, id, user);
                return;
            }

            // PUT /api/ratings/{id} - Bewertung aktualisieren
            // POST /api/ratings/{id}/like - Like hinzufügen
            // POST /api/ratings/{id}/confirm - Bewertung bestätigen
            var matchRatingId = Regex.Match(path, @"^/api/ratings/(?<id>\d+)(/(?<action>like|confirm))?$");
            if (matchRatingId.Success)
            {
                var ratingId = int.Parse(matchRatingId.Groups["id"].Value);
                var action = matchRatingId.Groups["action"]?.Value;

                if (req.HttpMethod == "PUT" && string.IsNullOrEmpty(action))
                { await Controllers.RatingController.UpdateAsync(ctx, _store, ratingId, user); return; } // Aktualisiere Bewertung

                if (req.HttpMethod == "POST" && action == "like")
                { await Controllers.RatingController.LikeAsync(ctx, _store, ratingId, user); return; } // Like zu Bewertung

                if (req.HttpMethod == "POST" && action == "confirm")
                { await Controllers.RatingController.ConfirmAsync(ctx, _store, ratingId, user); return; } // Bestätige Bewertung
            }

            // --- Leaderboard - Top Medien oder Benutzer ---
            if (req.HttpMethod == "GET" && path == "/api/leaderboard")
            {
                var type = req.QueryString?["type"]; // "users" oder "media"
                await Controllers.LeaderboardController.GetAsync(ctx, _store, type);
                return;

            }
            // --- Recommendations - Personalisierte Empfehlungen ---
            if (req.HttpMethod == "GET" && path == "/api/recommendations")
            {
                await Controllers.RecommendationController.GetAsync(ctx, _store, user);
                return;
            }

            // --- 404 - Route nicht gefunden ---
            await WriteJsonAsync(ctx, 404, new { error = "Not Found" });
        }
        catch (Exception ex)
        {
            // Fehlerbehandlung - gebe 500 mit Fehlermeldung zurück
            await WriteJsonAsync(ctx, 500, new { error = "Server error", detail = ex.Message });
        }
    }

    // ---------- Helpers ----------

    // Liest JSON aus Request-Body und deserialisiert zu Typ T
    public static async Task<T?> ReadJsonAsync<T>(HttpListenerRequest req)
    {
        var enc = req.ContentEncoding ?? System.Text.Encoding.UTF8; // Verwende UTF8 wenn keine Encoding angegeben
        using var ms = new MemoryStream();
        await req.InputStream.CopyToAsync(ms); // Lese Request-Stream
        var json = enc.GetString(ms.ToArray()); // Konvertiere zu String

        if (string.IsNullOrWhiteSpace(json)) return default; // Leerer Body = null

        // Deserialisiere JSON case-insensitive
        return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
    }

    // Schreibt JSON-Response mit Status-Code
    public static async Task WriteJsonAsync(HttpListenerContext ctx, int statusCode, object obj)
    {
        var json = JsonSerializer.Serialize(obj); // Serialisiere Objekt zu JSON
        var buffer = System.Text.Encoding.UTF8.GetBytes(json); // Konvertiere zu Bytes
        ctx.Response.ContentType = "application/json"; // Setze Content-Type Header
        ctx.Response.StatusCode = statusCode; // Setze Status-Code
        await ctx.Response.OutputStream.WriteAsync(buffer, 0, buffer.Length); // Schreibe Daten
        ctx.Response.Close(); // Schließe Connection
    }
}

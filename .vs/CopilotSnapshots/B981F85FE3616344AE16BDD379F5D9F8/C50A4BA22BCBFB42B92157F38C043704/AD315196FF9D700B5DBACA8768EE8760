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

    public Router(IMrpRepository store, AuthService auth)
    {
        _store = store;
        _auth = auth;
    }

    public async Task HandleAsync(HttpListenerContext ctx)
    {
        try
        {
            var req = ctx.Request;
            var res = ctx.Response;

            // --- CORS ---
            res.Headers.Add("Access-Control-Allow-Origin", "*");
            res.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Authorization");
            if (req.HttpMethod == "OPTIONS")
            {
                res.StatusCode = (int)HttpStatusCode.NoContent;
                res.Close();
                return;
            }

            var path = req.Url!.AbsolutePath.TrimEnd('/');
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {req.HttpMethod} {path}");

           
            // Public endpoints
            // ---------------------
            if (req.HttpMethod == "POST" && path == "/api/users/register")
            { await Controllers.AuthController.RegisterAsync(ctx, _store); return; }

            if (req.HttpMethod == "POST" && path == "/api/users/login")
            { await Controllers.AuthController.LoginAsync(ctx, _store); return; }

            // Protected (Bearer)
            // ---------------------
            var user = _auth.ValidateBearer(req.Headers["Authorization"]);
            if (user is null)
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

            // Rating-History
            var matchUserRatings = Regex.Match(path, @"^/api/users/(?<id>\d+)/ratings$");
            if (req.HttpMethod == "GET" && matchUserRatings.Success)
            {
                var id = int.Parse(matchUserRatings.Groups["id"].Value);
                await Controllers.RatingController.GetUserRatingsAsync(ctx, _store, id, user);
                return;
            }

            // --- Media collection ---
            if (req.HttpMethod == "POST" && path == "/api/media")
            { await Controllers.MediaController.CreateAsync(ctx, _store, user); return; }

            if (req.HttpMethod == "GET" && path == "/api/media")
            { await Controllers.MediaController.SearchAsync(ctx, _store); return; }

            // --- Media by id ---
            var matchMediaId = Regex.Match(path, @"^/api/media/(?<id>\d+)$");
            if (matchMediaId.Success)
            {
                var id = int.Parse(matchMediaId.Groups["id"].Value);
                if (req.HttpMethod == "GET")
                { await Controllers.MediaController.GetByIdAsync(ctx, _store, id); return; }
                if (req.HttpMethod == "PUT")
                { await Controllers.MediaController.UpdateAsync(ctx, _store, id, user); return; }
                if (req.HttpMethod == "DELETE")
                { await Controllers.MediaController.DeleteAsync(ctx, _store, id, user); return; }
            }

            // --- Favorites on media ---
            var matchFav = Regex.Match(path, @"^/api/media/(?<id>\d+)/favorite$");
            if (matchFav.Success)
            {
                var id = int.Parse(matchFav.Groups["id"].Value);
                if (req.HttpMethod == "POST")
                { await Controllers.MediaController.FavoriteAsync(ctx, _store, id, user); return; }
                if (req.HttpMethod == "DELETE")
                { await Controllers.MediaController.UnfavoriteAsync(ctx, _store, id, user); return; }
            }

            // --- Ratings ---
            // POST /api/media/{id}/rate
            var matchRate = Regex.Match(path, @"^/api/media/(?<id>\d+)/rate$");
            if (req.HttpMethod == "POST" && matchRate.Success)
            {
                var id = int.Parse(matchRate.Groups["id"].Value);
                await Controllers.RatingController.RateAsync(ctx, _store, id, user);
                return;
            }

            // PUT /api/ratings/{id}
            // POST /api/ratings/{id}/like
            // POST /api/ratings/{id}/confirm
            var matchRatingId = Regex.Match(path, @"^/api/ratings/(?<id>\d+)(/(?<action>like|confirm))?$");
            if (matchRatingId.Success)
            {
                var ratingId = int.Parse(matchRatingId.Groups["id"].Value);
                var action = matchRatingId.Groups["action"]?.Value;

                if (req.HttpMethod == "PUT" && string.IsNullOrEmpty(action))
                { await Controllers.RatingController.UpdateAsync(ctx, _store, ratingId, user); return; }

                if (req.HttpMethod == "POST" && action == "like")
                { await Controllers.RatingController.LikeAsync(ctx, _store, ratingId, user); return; }

                if (req.HttpMethod == "POST" && action == "confirm")
                { await Controllers.RatingController.ConfirmAsync(ctx, _store, ratingId, user); return; }
            }

            // --- Leaderboard ---
            if (req.HttpMethod == "GET" && path == "/api/leaderboard")
            {
                var type = req.QueryString?["type"]; // "users" | "media"
                await Controllers.LeaderboardController.GetAsync(ctx, _store, type);
                return;

            }
            // --- Recommendations ---
            if (req.HttpMethod == "GET" && path == "/api/recommendations")
            {
                await Controllers.RecommendationController.GetAsync(ctx, _store, user);
                return;
            }

            // --- 404 ---
            await WriteJsonAsync(ctx, 404, new { error = "Not Found" });
        }
        catch (Exception ex)
        {
            await WriteJsonAsync(ctx, 500, new { error = "Server error", detail = ex.Message });
        }
    }

    // ---------- Helpers ----------

    public static async Task<T?> ReadJsonAsync<T>(HttpListenerRequest req)
    {
        var enc = req.ContentEncoding ?? System.Text.Encoding.UTF8;
        using var ms = new MemoryStream();
        await req.InputStream.CopyToAsync(ms);
        var json = enc.GetString(ms.ToArray());

        if (string.IsNullOrWhiteSpace(json)) return default;

        return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
    }

    public static async Task WriteJsonAsync(HttpListenerContext ctx, int statusCode, object obj)
    {
        var json = JsonSerializer.Serialize(obj);
        var buffer = System.Text.Encoding.UTF8.GetBytes(json);
        ctx.Response.ContentType = "application/json";
        ctx.Response.StatusCode = statusCode;
        await ctx.Response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        ctx.Response.Close();
    }
}

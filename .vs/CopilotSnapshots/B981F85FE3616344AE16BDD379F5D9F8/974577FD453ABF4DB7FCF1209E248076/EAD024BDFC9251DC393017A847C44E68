using System.Net;
using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Mrp.Server.Controllers;

public static class RatingController
{
    public record RateDto(int Stars, string? Comment);
    public record UpdateDto(int Stars, string? Comment);

    // POST /api/media/{id}/rate
    public static async Task RateAsync(HttpListenerContext ctx, IMrpRepository store, int mediaId, User requester)
    {
        var media = store.GetMediaById(mediaId);
        if (media is null)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 404, new { error = "media not found" }); return; }

        var dto = await Mrp.Server.Http.Router.ReadJsonAsync<RateDto>(ctx.Request);
        if (dto is null || dto.Stars < 1 || dto.Stars > 5)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 400, new { error = "stars must be 1..5" }); return; }

        var existing = store.Ratings.FirstOrDefault(r => r.MediaId == mediaId && r.UserId == requester.Id);
        if (existing is null)
        {
            var rating = new Rating
            {
                MediaId = mediaId,
                UserId = requester.Id,
                Stars = dto.Stars,
                Comment = dto.Comment?.Trim(),
                IsConfirmed = false
            };
            rating = store.CreateRating(rating);
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 201, rating);
        }
        else
        {
            existing.Stars = dto.Stars;
            existing.Comment = dto.Comment?.Trim();
            existing.IsConfirmed = false;
            existing.UpdatedAt = DateTime.UtcNow;
            store.UpdateRating(existing);
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, existing);
        }

        store.RecalculateMediaScore(mediaId);
    }

    // PUT /api/ratings/{id}
    public static async Task UpdateAsync(HttpListenerContext ctx, IMrpRepository store, int ratingId, User requester)
    {
        var rating = store.GetRatingById(ratingId);
        if (rating is null)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 404, new { error = "rating not found" }); return; }

        if (rating.UserId != requester.Id)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 403, new { error = "not allowed" }); return; }

        var dto = await Mrp.Server.Http.Router.ReadJsonAsync<UpdateDto>(ctx.Request);
        if (dto is null || dto.Stars < 1 || dto.Stars > 5)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 400, new { error = "invalid body" }); return; }

        rating.Stars = dto.Stars;
        rating.Comment = dto.Comment?.Trim();
        rating.IsConfirmed = false;
        rating.UpdatedAt = DateTime.UtcNow;

        store.UpdateRating(rating);
        store.RecalculateMediaScore(rating.MediaId);
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, rating);
    }

    // POST /api/ratings/{id}/like
    public static async Task LikeAsync(HttpListenerContext ctx, IMrpRepository store, int ratingId, User requester)
    {
        var rating = store.GetRatingById(ratingId);
        if (rating is null)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 404, new { error = "rating not found" }); return; }

        rating.LikedBy.Add(requester.Id);
        store.UpdateRating(rating);
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, new { likes = rating.LikedBy.Count });
    }

    // POST /api/ratings/{id}/confirm
    public static async Task ConfirmAsync(HttpListenerContext ctx, IMrpRepository store, int ratingId, User requester)
    {
        var rating = store.GetRatingById(ratingId);
        if (rating is null)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 404, new { error = "rating not found" }); return; }

        var media = store.GetMediaById(rating.MediaId);
        if (media is null)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 404, new { error = "media not found" }); return; }

        if (media.CreatorUserId != requester.Id)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 403, new { error = "only media owner can confirm" }); return; }

        rating.IsConfirmed = true;
        store.UpdateRating(rating);
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, new { confirmed = true });
    }

    // GET /api/users/{id}/ratings
    public static async Task GetUserRatingsAsync(HttpListenerContext ctx, IMrpRepository store, int userId, User requester)
    {
        if (requester.Id != userId)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 403, new { error = "not allowed" }); return; }

        var list = store.Ratings.Where(r => r.UserId == userId).ToList();
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, list);
    }
}

using System.Net;
using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Mrp.Server.Controllers;

public static class RatingController
{
    public record RateDto(int Stars, string? Comment);
    public record UpdateDto(int Stars, string? Comment);

    // Erstellt oder aktualisiert eine Bewertung für ein Medium
    public static async Task RateAsync(HttpListenerContext ctx, IMrpRepository store, int mediaId, User requester)
    {
        var media = store.GetMediaById(mediaId); // Prüfe ob Medium existiert
        if (media is null)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 404, new { error = "media not found" }); return; }

        var dto = await Mrp.Server.Http.Router.ReadJsonAsync<RateDto>(ctx.Request); // Lese Bewertungs-Daten
        
        // Validiere dass Stars zwischen 1 und 5 liegen
        if (dto is null || dto.Stars < 1 || dto.Stars > 5)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 400, new { error = "stars must be 1..5" }); return; }

        // Prüfe ob Benutzer bereits dieses Medium bewertet hat
        var existing = store.Ratings.FirstOrDefault(r => r.MediaId == mediaId && r.UserId == requester.Id);
        if (existing is null)
        {
            // Erstelle neue Bewertung
            var rating = new Rating
            {
                MediaId = mediaId,
                UserId = requester.Id,
                Stars = dto.Stars,
                Comment = dto.Comment?.Trim(),
                IsConfirmed = false
            };
            rating = store.CreateRating(rating); // Speichere neue Bewertung
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 201, rating);
        }
        else
        {
            // Aktualisiere existierende Bewertung
            existing.Stars = dto.Stars;
            existing.Comment = dto.Comment?.Trim();
            existing.IsConfirmed = false; // Zurücksetzen von Bestätigung beim Update
            existing.UpdatedAt = DateTime.UtcNow;
            store.UpdateRating(existing); // Speichere Änderungen
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, existing);
        }

        store.RecalculateMediaScore(mediaId); // Aktualisiere Media-Score basierend auf allen Bewertungen
    }

    // Aktualisiert eine existierende Bewertung
    public static async Task UpdateAsync(HttpListenerContext ctx, IMrpRepository store, int ratingId, User requester)
    {
        var rating = store.GetRatingById(ratingId); // Suche Bewertung nach ID
        if (rating is null)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 404, new { error = "rating not found" }); return; }

        // Nur der Ersteller darf die Bewertung ändern
        if (rating.UserId != requester.Id)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 403, new { error = "not allowed" }); return; }

        var dto = await Mrp.Server.Http.Router.ReadJsonAsync<UpdateDto>(ctx.Request); // Lese neue Daten
        
        // Validiere Stars
        if (dto is null || dto.Stars < 1 || dto.Stars > 5)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 400, new { error = "invalid body" }); return; }

        // Aktualisiere Bewertung
        rating.Stars = dto.Stars;
        rating.Comment = dto.Comment?.Trim();
        rating.IsConfirmed = false; // Zurücksetzen von Bestätigung beim Update
        rating.UpdatedAt = DateTime.UtcNow;

        store.UpdateRating(rating); // Speichere in Datenbank
        store.RecalculateMediaScore(rating.MediaId); // Neu-Berechne Media-Score
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, rating);
    }

    // Fügt einen Like zur Bewertung hinzu
    public static async Task LikeAsync(HttpListenerContext ctx, IMrpRepository store, int ratingId, User requester)
    {
        var rating = store.GetRatingById(ratingId); // Suche Bewertung
        if (rating is null)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 404, new { error = "rating not found" }); return; }

        rating.LikedBy.Add(requester.Id); // Füge Benutzer zur LikedBy-Liste hinzu
        store.UpdateRating(rating); // Speichere Update
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, new { likes = rating.LikedBy.Count }); // Gebe neue Like-Anzahl zurück
    }

    // Bestätigt eine Bewertung (nur für Media-Creator)
    public static async Task ConfirmAsync(HttpListenerContext ctx, IMrpRepository store, int ratingId, User requester)
    {
        var rating = store.GetRatingById(ratingId); // Suche Bewertung
        if (rating is null)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 404, new { error = "rating not found" }); return; }

        var media = store.GetMediaById(rating.MediaId); // Suche zugehöriges Medium
        if (media is null)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 404, new { error = "media not found" }); return; }

        // Nur der Media-Creator kann Bewertungen bestätigen
        if (media.CreatorUserId != requester.Id)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 403, new { error = "only media owner can confirm" }); return; }

        rating.IsConfirmed = true; // Markiere als bestätigt
        store.UpdateRating(rating); // Speichere in Datenbank
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, new { confirmed = true });
    }

    // Ruft alle Bewertungen eines Benutzers ab
    public static async Task GetUserRatingsAsync(HttpListenerContext ctx, IMrpRepository store, int userId, User requester)
    {
        // Benutzer können nur ihre eigenen Bewertungen sehen
        if (requester.Id != userId)
        { await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 403, new { error = "not allowed" }); return; }

        var list = store.Ratings.Where(r => r.UserId == userId).ToList(); // Hole alle Bewertungen dieses Benutzers
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, 200, list);
    }
}

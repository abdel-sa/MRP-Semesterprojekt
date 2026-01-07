using System.Net;
using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Mrp.Server.Controllers;

public static class MediaController
{
    public record MediaCreateDto(string Title, string Description, string MediaType, int ReleaseYear, List<string> Genres, int AgeRestriction);
    public record MediaUpdateDto(string Title, string Description, string MediaType, int ReleaseYear, List<string> Genres, int AgeRestriction);

    /// <summary>
    /// Erstellt ein neues Medienelement. Validiert Eingaben, normalisiert Daten,
    /// setzt den aktuellen Benutzer als Creator und speichert das Medium.
    /// </summary>
    public static async Task CreateAsync(HttpListenerContext ctx, IMrpRepository store, Mrp.Server.Models.User requester)
    {
        var dto = await Mrp.Server.Http.Router.ReadJsonAsync<MediaCreateDto>(ctx.Request);
        if (dto is null || string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrWhiteSpace(dto.MediaType))
        {
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.BadRequest, new { error = "invalid body" });
            return;
        }

        var media = new Media
        {
            CreatorUserId = requester.Id,
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim() ?? "",
            MediaType = dto.MediaType.Trim().ToLowerInvariant(),
            ReleaseYear = dto.ReleaseYear,
            AgeRestriction = dto.AgeRestriction,
            Genres = dto.Genres?.Select(g => g.Trim().ToLowerInvariant()).Distinct().ToList() ?? new List<string>()
        };

        media = store.CreateMedia(media);
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Created, media);
    }

    /// <summary>
    /// Ruft ein Medienelement nach ID ab. Gibt 404 zurück, falls nicht gefunden.
    /// </summary>
    public static async Task GetByIdAsync(HttpListenerContext ctx, IMrpRepository store, int id)
    {
        var media = store.GetMediaById(id);
        if (media is null)
        {
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.NotFound, new { error = "media not found" });
            return;
        }
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.OK, media);
    }

    /// <summary>
    /// Aktualisiert ein Medienelement. Nur der Creator kann es ändern.
    /// Validiert Eingaben, aktualisiert die Daten und speichert.
    /// </summary>
    public static async Task UpdateAsync(HttpListenerContext ctx, IMrpRepository store, int id, Mrp.Server.Models.User requester)
    {
        var media = store.GetMediaById(id);
        if (media is null)
        {
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.NotFound, new { error = "media not found" });
            return;
        }
        if (media.CreatorUserId != requester.Id)
        {
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Forbidden, new { error = "only creator can update" });
            return;
        }

        var dto = await Mrp.Server.Http.Router.ReadJsonAsync<MediaUpdateDto>(ctx.Request);
        if (dto is null)
        {
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.BadRequest, new { error = "invalid body" });
            return;
        }

        media.Title = dto.Title;
        media.Description = dto.Description ?? "";
        media.MediaType = dto.MediaType.Trim().ToLowerInvariant();
        media.ReleaseYear = dto.ReleaseYear;
        media.AgeRestriction = dto.AgeRestriction;
        media.Genres = dto.Genres?.Select(g => g.Trim().ToLowerInvariant()).Distinct().ToList() ?? new List<string>();

        var ok = store.UpdateMedia(media);
        if (!ok)
        {
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.InternalServerError, new { error = "failed to update media" });
            return;
        }

        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.OK, media);
    }

    /// <summary>
    /// Löscht ein Medienelement. Nur der Creator kann es löschen.
    /// Entfernt auch alle zugehörigen Favoriten.
    /// </summary>
    public static async Task DeleteAsync(HttpListenerContext ctx, IMrpRepository store, int id, Mrp.Server.Models.User requester)
    {
        var media = store.GetMediaById(id);
        if (media is null)
        {
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.NotFound, new { error = "media not found" });
            return;
        }
        if (media.CreatorUserId != requester.Id)
        {
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Forbidden, new { error = "only creator can delete" });
            return;
        }

        var ok = store.DeleteMedia(id);
        if (!ok)
        {
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.InternalServerError, new { error = "failed to delete" });
            return;
        }

        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.NoContent, new { });
    }

    /// <summary>
    /// Sucht nach Medien mit optionalen Filtern (Titel, Genre, Typ, Jahr, Altersfreigabe, Mindest-Score).
    /// Unterstützt Sortierung nach Titel, Jahr oder Score.
    /// </summary>
    public static async Task SearchAsync(HttpListenerContext ctx, IMrpRepository store)
    {
        var q = ctx.Request.QueryString;
        string? title = q["title"];
        string? genre = q["genre"];
        string? mediaType = q["mediaType"];
        int.TryParse(q["releaseYear"], out int releaseYear);
        int.TryParse(q["ageRestriction"], out int ageRestriction);
        double.TryParse(q["minScore"], out double minScore);
        string? sortBy = q["sortBy"];

        IEnumerable<Media> res = store.Media;

        // Filter by title (partial match, case-insensitive)
        if (!string.IsNullOrWhiteSpace(title))
        {
            var t = title.Trim().ToLowerInvariant();
            res = res.Where(m => m.Title.ToLowerInvariant().Contains(t));
        }
        
        // Filter by genre (case-insensitive)
        if (!string.IsNullOrWhiteSpace(genre))
        {
            var g = genre.Trim().ToLowerInvariant();
            res = res.Where(m => m.Genres.Contains(g, StringComparer.OrdinalIgnoreCase));
        }
        
        // Filter by media type (case-insensitive)
        if (!string.IsNullOrWhiteSpace(mediaType))
        {
            var mt = mediaType.Trim().ToLowerInvariant();
            res = res.Where(m => m.MediaType == mt);
        }
        
        // Filter by release year
        if (releaseYear > 0) res = res.Where(m => m.ReleaseYear == releaseYear);
        
        // Filter by age restriction (max age)
        if (ageRestriction > 0) res = res.Where(m => m.AgeRestriction <= ageRestriction);
        
        // Filter by minimum score (rating)
        if (minScore > 0) res = res.Where(m => m.Score >= minScore);

        // Sort results
        res = sortBy?.ToLowerInvariant() switch
        {
            "title" => res.OrderBy(m => m.Title),
            "year" => res.OrderBy(m => m.ReleaseYear),
            "score" => res.OrderByDescending(m => m.Score),
            _ => res
        };

        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.OK, res.ToList());
    }

    /// <summary>
    /// Fügt ein Medium zur Favoritenliste des aktuellen Benutzers hinzu.
    /// </summary>
    public static async Task FavoriteAsync(HttpListenerContext ctx, IMrpRepository store, int id, Mrp.Server.Models.User requester)
    {
        var media = store.GetMediaById(id);
        if (media is null)
        {
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.NotFound, new { error = "media not found" });
            return;
        }
        store.AddFavorite(requester.Id, id);
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.OK, new { ok = true });
    }

    /// <summary>
    /// Entfernt ein Medium aus der Favoritenliste des aktuellen Benutzers.
    /// </summary>
    public static async Task UnfavoriteAsync(HttpListenerContext ctx, IMrpRepository store, int id, Mrp.Server.Models.User requester)
    {
        var media = store.GetMediaById(id);
        if (media is null)
        {
            await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.NotFound, new { error = "media not found" });
            return;
        }
        store.RemoveFavorite(requester.Id, id);
        await Mrp.Server.Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.NoContent, new { });
    }
}

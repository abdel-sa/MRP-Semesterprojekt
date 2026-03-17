using System.Net;
using Mrp.Server.Storage;

namespace Mrp.Server.Controllers;

public static class UsersController
{
    // Ruft das Profil eines Benutzers ab
    public static async Task GetProfileAsync(
        HttpListenerContext ctx,
        IMrpRepository store,
        int id,
        Mrp.Server.Models.User requester)
    {
        var user = store.Users.FirstOrDefault(u => u.Id == id); // Suche Benutzer nach ID

        // Benutzer nicht gefunden
        if (user is null)
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.NotFound, new { error = "user not found" });
            return;
        }

        // Nur der Benutzer selbst darf sein Profil sehen
        if (requester.Id != user.Id)
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Forbidden, new { error = "not allowed" });
            return;
        }

        // Erstelle Profil-Objekt mit Benutzerdaten und Stats
        var profile = new
        {
            id = user.Id,
            username = user.Username,
            email = user.Email,
            stats = new
            {
                totalRatings = 0, // TODO: Berechne tatsächliche Anzahl von Ratings
                averageScore = 0.0, // TODO: Berechne Durchschnitt der vergebenen Sterne
                favoriteGenre = (string?)null // TODO: Berechne Lieblingsgenre aus Ratings
            }
        };

        await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.OK, profile);
    }

    // Ruft die Favoriten eines Benutzers ab
    public static async Task GetFavoritesAsync(
        HttpListenerContext ctx,
        IMrpRepository store,
        int id,
        Mrp.Server.Models.User requester)
    {
        // Nur der Benutzer selbst darf seine Favoriten sehen
        if (requester.Id != id)
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Forbidden, new { error = "not allowed" });
            return;
        }

        // Sammle alle Favoriten-IDs des Benutzers
        var favIds = store.Favorites
            .Where(f => f.userId == id)
            .Select(f => f.mediaId)
            .ToHashSet();

        // Hole alle Medien-Objekte zu den Favoriten-IDs
        var items = store.Media
            .Where(m => favIds.Contains(m.Id))
            .ToList();

        await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.OK, items);
    }
}

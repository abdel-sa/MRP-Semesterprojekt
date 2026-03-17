using System.Net;
using Mrp.Server.Storage;

namespace Mrp.Server.Controllers;

public static class UsersController
{
    public static async Task GetProfileAsync(
        HttpListenerContext ctx,
        IMrpRepository store,
        int id,
        Mrp.Server.Models.User requester)
    {
        var user = store.Users.FirstOrDefault(u => u.Id == id);

        if (user is null)
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.NotFound, new { error = "user not found" });
            return;
        }

        if (requester.Id != user.Id)
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Forbidden, new { error = "not allowed" });
            return;
        }

        var profile = new
        {
            id = user.Id,
            username = user.Username,
            email = user.Email,
            stats = new
            {
                totalRatings = 0,
                averageScore = 0.0,
                favoriteGenre = (string?)null
            }
        };

        await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.OK, profile);
    }

    //Favorites-Endpoint
    public static async Task GetFavoritesAsync(
        HttpListenerContext ctx,
        IMrpRepository store,
        int id,
        Mrp.Server.Models.User requester)
    {
        if (requester.Id != id)
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Forbidden, new { error = "not allowed" });
            return;
        }

        var favIds = store.Favorites
            .Where(f => f.userId == id)
            .Select(f => f.mediaId)
            .ToHashSet();

        var items = store.Media
            .Where(m => favIds.Contains(m.Id))
            .ToList();

        await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.OK, items);
    }
}

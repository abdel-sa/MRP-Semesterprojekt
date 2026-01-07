using System.Net;
using Mrp.Server.Models;
using Mrp.Server.Storage;
using BCrypt.Net;

namespace Mrp.Server.Controllers;

public static class AuthController
{
    public record RegisterDto(string Username, string Password);
    public record LoginDto(string Username, string Password);

    /// <summary>
    /// Registriert einen neuen Benutzer. Validiert Eingaben, prüft auf Duplikate,
    /// hasht das Passwort mit BCrypt und speichert den Benutzer.
    /// </summary>
    public static async Task RegisterAsync(HttpListenerContext ctx, IMrpRepository store)
    {
        var dto = await Http.Router.ReadJsonAsync<RegisterDto>(ctx.Request);

        if (dto is null || string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.BadRequest, new { error = "username and password required" });
            return;
        }

        if (store.Users.Any(u => string.Equals(u.Username, dto.Username, StringComparison.OrdinalIgnoreCase)))
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Conflict, new { error = "username already exists" });
            return;
        }

        var user = new User
        {
            Username = dto.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
        };

        user = store.AddUser(user);

        await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Created, new { id = user.Id, username = user.Username });
    }

    /// <summary>
    /// Authentifiziert einen Benutzer. Validiert Benutzername und Passwort,
    /// vergleicht mit BCrypt und gibt bei erfolgreicher Authentifizierung einen Token aus.
    /// </summary>
    public static async Task LoginAsync(HttpListenerContext ctx, IMrpRepository store)
    {
        var dto = await Http.Router.ReadJsonAsync<LoginDto>(ctx.Request);

        if (dto is null)
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.BadRequest, new { error = "invalid body" });
            return;
        }
        var user = store.GetUserByUsername(dto.Username);

        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Unauthorized, new { error = "invalid credentials" });
            return;
        }
        var token = store.IssueToken(user);

        await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.OK, new
        {
            token = token.Value,
            userId = user.Id
        });
    }
}

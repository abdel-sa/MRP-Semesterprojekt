using System.Net;
using Mrp.Server.Models;
using Mrp.Server.Storage;
using BCrypt.Net;

namespace Mrp.Server.Controllers;

public static class AuthController
{
    public record RegisterDto(string Username, string Password);
    public record LoginDto(string Username, string Password);

    // Registriert einen neuen Benutzer
    public static async Task RegisterAsync(HttpListenerContext ctx, IMrpRepository store)
    {
        var dto = await Http.Router.ReadJsonAsync<RegisterDto>(ctx.Request); // Lese JSON aus Request

        // Validiere dass Username und Password nicht leer sind
        if (dto is null || string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.BadRequest, new { error = "username and password required" });
            return;
        }

        // Prüfe ob Benutzer mit diesem Namen bereits existiert
        if (store.Users.Any(u => u.Username.Equals(dto.Username, StringComparison.OrdinalIgnoreCase)))
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Conflict, new { error = "username already exists" });
            return;
        }

        // Erstelle neuen Benutzer mit gehashtem Passwort
        var user = new User
        {
            Username = dto.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password) // Hashe Passwort mit BCrypt
        };

        user = store.AddUser(user); // Speichere Benutzer in Datenbank

        // Gebe neue Benutzer-ID und Username zurück
        await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Created, new { id = user.Id, username = user.Username });
    }

    // Authentifiziert einen Benutzer und gibt Token aus
    public static async Task LoginAsync(HttpListenerContext ctx, IMrpRepository store)
    {
        var dto = await Http.Router.ReadJsonAsync<LoginDto>(ctx.Request); // Lese Login-Daten

        // Validiere dass Daten vorhanden sind
        if (dto is null)
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.BadRequest, new { error = "invalid body" });
            return;
        }
        
        var user = store.GetUserByUsername(dto.Username); // Suche Benutzer nach Username

        // Prüfe ob Benutzer existiert und Passwort korrekt ist
        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
        {
            await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.Unauthorized, new { error = "invalid credentials" });
            return;
        }
        
        var token = store.IssueToken(user); // Generiere neuen Token für Benutzer

        // Gebe Token und User-ID zurück
        await Http.Router.WriteJsonAsync(ctx, (int)HttpStatusCode.OK, new
        {
            token = token.Value,
            userId = user.Id
        });
    }
}

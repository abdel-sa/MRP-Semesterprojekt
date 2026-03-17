using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Semesterprojekt.Services
{
    public class AuthService
    {
        private readonly IMrpRepository _store;

        // Initialisiere AuthService mit Repository
        public AuthService(IMrpRepository store)
        {
            _store = store;
        }

        // Validiert Bearer-Token aus Authorization Header und gibt zugehörigen User zurück
        public User? ValidateBearer(string? authHeader)
        {
            if (string.IsNullOrWhiteSpace(authHeader)) return null; // Header leer = ungültig

            if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null; // Muss mit "Bearer " beginnen

            var value = authHeader.Substring("Bearer ".Length).Trim(); // Extrahiere Token-Wert nach "Bearer "

            // Prüfe ob Token in Repository existiert
            if (!_store.TryGetToken(value, out var token) || token is null)
                return null;

            // Finde und gebe User mit Token-UserId zurück
            return _store.Users.FirstOrDefault(u => u.Id == token.UserId);
        }
    }
}

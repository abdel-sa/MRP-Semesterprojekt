using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Semesterprojekt.Services
{
    public class AuthService
    {
        private readonly IMrpRepository _store;

        public AuthService(IMrpRepository store)
        {
            _store = store;
        }

        public User? ValidateBearer(string? authHeader)
        {
            if (string.IsNullOrWhiteSpace(authHeader)) return null;
            if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null;

            var value = authHeader.Substring("Bearer ".Length).Trim();

            if (!_store.TryGetToken(value, out var token) || token is null)
                return null;

            return _store.Users.FirstOrDefault(u => u.Id == token.UserId);
        }
    }
}

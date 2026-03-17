using Mrp.Server.Models;
using System.Collections.Concurrent;

namespace Mrp.Server.Storage;

public interface IMrpRepository
{
    // In-Memory Collections für schnellen Zugriff
    List<User> Users { get; }
    List<Media> Media { get; }
    List<Rating> Ratings { get; }
    HashSet<(int userId, int mediaId)> Favorites { get; }

    // Token-Storage (Thread-sicher)
    ConcurrentDictionary<string, Token> Tokens { get; }

    // ID-Generierung für neue Entities
    int NextUserId();
    int NextMediaId();
    int NextRatingId();

    // User operations - Persistierung möglich in DB-Implementierung
    User AddUser(User user); // Füge neuen Benutzer hinzu
    User? GetUserByUsername(string username); // Suche Benutzer nach Username

    // Token operations - Authentifizierung
    Token IssueToken(User user); // Generiere neuen Token
    bool TryGetToken(string value, out Token? token); // Validiere Token

    // Media operations - CRUD für Medien
    Media CreateMedia(Media media); // Erstelle neues Medium
    Media? GetMediaById(int id); // Hole Medium nach ID
    bool UpdateMedia(Media media); // Aktualisiere Medium
    bool DeleteMedia(int id); // Lösche Medium mit Cascade

    // Rating operations - CRUD für Bewertungen
    Rating CreateRating(Rating rating); // Erstelle neue Bewertung
    Rating? GetRatingById(int id); // Hole Bewertung nach ID
    bool UpdateRating(Rating rating); // Aktualisiere Bewertung

    // Favorite operations - Favoriten-Management
    void AddFavorite(int userId, int mediaId); // Füge Favorit hinzu
    void RemoveFavorite(int userId, int mediaId); // Entferne Favorit
    void RemoveFavoritesByMedia(int mediaId); // Lösche alle Favoriten für ein Medium

    // Misc - Hilfsfunktionen
    void RecalculateMediaScore(int mediaId); // Berechne Average Score neu
}

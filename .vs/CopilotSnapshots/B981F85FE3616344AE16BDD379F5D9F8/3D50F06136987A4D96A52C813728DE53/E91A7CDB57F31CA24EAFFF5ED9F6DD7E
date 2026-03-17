using Mrp.Server.Models;
using System.Collections.Concurrent;

namespace Mrp.Server.Storage;

public class InMemoryStore : IMrpRepository
{
    // ID-Counter für Thread-sichere Generierung
    private int _userId = 0;
    private int _mediaId = 0;
    private int _ratingId = 0;

    // In-Memory Collections für alle Daten
    public List<User> Users { get; } = new();
    public List<Media> Media { get; } = new();

    // Bewertungen & Favoriten
    public List<Rating> Ratings { get; } = new();
    public HashSet<(int userId, int mediaId)> Favorites { get; } = new();

    // Token-Speicherung
    public ConcurrentDictionary<string, Token> Tokens { get; } = new();

    // Generiere nächste eindeutige ID (Thread-sicher mit Interlocked)
    public int NextUserId() => Interlocked.Increment(ref _userId);
    public int NextMediaId() => Interlocked.Increment(ref _mediaId);
    public int NextRatingId() => Interlocked.Increment(ref _ratingId);

    // Füge neuen Benutzer zu In-Memory Liste hinzu
    public User AddUser(User user)
    {
        Users.Add(user);
        return user;
    }

    // Suche Benutzer nach Username (case-insensitive)
    public User? GetUserByUsername(string username) => Users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));

    // Generiere neuen Token für Benutzer und speichere in Dictionary
    public Token IssueToken(User user)
    {
        var value = $"{user.Username}-mrpToken"; // Erstelle Token-Wert
        var t = new Token { Value = value, UserId = user.Id };
        Tokens[value] = t; // Speichere in ConcurrentDictionary
        return t;
    }

    // Versuche Token aus Dictionary zu finden
    public bool TryGetToken(string value, out Token? token)
    {
        return Tokens.TryGetValue(value, out token);
    }

    // ========== Media operations ==========

    // Erstelle neues Medium mit generierter ID
    public Media CreateMedia(Media media)
    {
        media.Id = NextMediaId(); // Generiere eindeutige ID
        Media.Add(media);
        return media;
    }

    // Suche Medium nach ID
    public Media? GetMediaById(int id) => Media.FirstOrDefault(m => m.Id == id);

    // Aktualisiere Medium in Liste
    public bool UpdateMedia(Media media)
    {
        var idx = Media.FindIndex(m => m.Id == media.Id); // Finde Index des Mediums
        if (idx < 0) return false; // Nicht gefunden
        Media[idx] = media; // Ersetze mit aktuellem Objekt
        return true;
    }

    // Lösche Medium und alle zugehörigen Daten
    public bool DeleteMedia(int id)
    {
        var media = Media.FirstOrDefault(m => m.Id == id);
        if (media is null) return false;
        Media.Remove(media); // Entferne Medium
        RemoveFavoritesByMedia(id); // Lösche alle Favoriten
        Ratings.RemoveAll(r => r.MediaId == id); // Lösche alle Bewertungen
        return true;
    }

    // ========== Rating operations ==========

    // Erstelle neue Bewertung mit generierter ID
    public Rating CreateRating(Rating rating)
    {
        rating.Id = NextRatingId(); // Generiere eindeutige ID
        Ratings.Add(rating);
        return rating;
    }

    // Suche Bewertung nach ID
    public Rating? GetRatingById(int id) => Ratings.FirstOrDefault(r => r.Id == id);

    // Aktualisiere Bewertung in Liste
    public bool UpdateRating(Rating rating)
    {
        var idx = Ratings.FindIndex(r => r.Id == rating.Id); // Finde Index der Bewertung
        if (idx < 0) return false; // Nicht gefunden
        Ratings[idx] = rating; // Ersetze mit aktuellem Objekt
        return true;
    }

    // ========== Favorite operations ==========

    // Füge Favorit hinzu
    public void AddFavorite(int userId, int mediaId) => Favorites.Add((userId, mediaId));
    
    // Lösche einen Favorit
    public void RemoveFavorite(int userId, int mediaId) => Favorites.Remove((userId, mediaId));
    
    // Lösche alle Favoriten für ein Medium
    public void RemoveFavoritesByMedia(int mediaId)
    {
        Favorites.RemoveWhere(f => f.mediaId == mediaId);
    }

    // ========== Misc ==========

    // Berechne durchschnittliche Sternebewertung und aktualisiere Media-Score
    public void RecalculateMediaScore(int mediaId)
    {
        var media = GetMediaById(mediaId);
        if (media is null) return;
        
        var ratings = Ratings.Where(r => r.MediaId == mediaId); // Sammle alle Bewertungen für Medium
        media.Score = ratings.Any() ? Math.Round(ratings.Average(r => r.Stars), 2) : 0.0; // Berechne Durchschnitt oder 0.0
    }
}

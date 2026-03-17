using Mrp.Server.Models;
using System.Collections.Concurrent;

namespace Mrp.Server.Storage;

public interface IMrpRepository
{
    List<User> Users { get; }
    List<Media> Media { get; }
    List<Rating> Ratings { get; }
    HashSet<(int userId, int mediaId)> Favorites { get; }

    ConcurrentDictionary<string, Token> Tokens { get; }

    int NextUserId();
    int NextMediaId();
    int NextRatingId();

    // User operations (implementations can persist to DB)
    User AddUser(User user);
    User? GetUserByUsername(string username);

    // Token operations
    Token IssueToken(User user);
    bool TryGetToken(string value, out Token? token);

    // Media operations
    Media CreateMedia(Media media);
    Media? GetMediaById(int id);
    bool UpdateMedia(Media media);
    bool DeleteMedia(int id);

    // Rating operations
    Rating CreateRating(Rating rating);
    Rating? GetRatingById(int id);
    bool UpdateRating(Rating rating);

    // Favorite operations
    void AddFavorite(int userId, int mediaId);
    void RemoveFavorite(int userId, int mediaId);
    void RemoveFavoritesByMedia(int mediaId);

    // Misc
    void RecalculateMediaScore(int mediaId);
}

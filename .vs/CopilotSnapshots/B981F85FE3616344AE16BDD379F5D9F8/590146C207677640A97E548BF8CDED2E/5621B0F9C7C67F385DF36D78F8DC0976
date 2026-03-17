using Mrp.Server.Models;
using System.Collections.Concurrent;

namespace Mrp.Server.Storage;

public class InMemoryStore : IMrpRepository
{
    private int _userId = 0;
    private int _mediaId = 0;
    private int _ratingId = 0;

    public List<User> Users { get; } = new();
    public List<Media> Media { get; } = new();

    // Ratings & Favorites
    public List<Rating> Ratings { get; } = new();
    public HashSet<(int userId, int mediaId)> Favorites { get; } = new();

    // Token-Storage
    public ConcurrentDictionary<string, Token> Tokens { get; } = new();

    public int NextUserId() => Interlocked.Increment(ref _userId);
    public int NextMediaId() => Interlocked.Increment(ref _mediaId);
    public int NextRatingId() => Interlocked.Increment(ref _ratingId);

    public User AddUser(User user)
    {
        Users.Add(user);
        return user;
    }

    public User? GetUserByUsername(string username) => Users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));

    public Token IssueToken(User user)
    {
        var value = $"{user.Username}-mrpToken";
        var t = new Token { Value = value, UserId = user.Id };
        Tokens[value] = t;
        return t;
    }

    public bool TryGetToken(string value, out Token? token)
    {
        return Tokens.TryGetValue(value, out token);
    }

    // Media operations
    public Media CreateMedia(Media media)
    {
        media.Id = NextMediaId();
        Media.Add(media);
        return media;
    }

    public Media? GetMediaById(int id) => Media.FirstOrDefault(m => m.Id == id);

    public bool UpdateMedia(Media media)
    {
        var idx = Media.FindIndex(m => m.Id == media.Id);
        if (idx < 0) return false;
        Media[idx] = media;
        return true;
    }

    public bool DeleteMedia(int id)
    {
        var media = Media.FirstOrDefault(m => m.Id == id);
        if (media is null) return false;
        Media.Remove(media);
        RemoveFavoritesByMedia(id);
        Ratings.RemoveAll(r => r.MediaId == id);
        return true;
    }

    // Rating operations
    public Rating CreateRating(Rating rating)
    {
        rating.Id = NextRatingId();
        Ratings.Add(rating);
        return rating;
    }

    public Rating? GetRatingById(int id) => Ratings.FirstOrDefault(r => r.Id == id);

    public bool UpdateRating(Rating rating)
    {
        var idx = Ratings.FindIndex(r => r.Id == rating.Id);
        if (idx < 0) return false;
        Ratings[idx] = rating;
        return true;
    }

    // Favorite operations
    public void AddFavorite(int userId, int mediaId) => Favorites.Add((userId, mediaId));
    public void RemoveFavorite(int userId, int mediaId) => Favorites.Remove((userId, mediaId));
    public void RemoveFavoritesByMedia(int mediaId)
    {
        Favorites.RemoveWhere(f => f.mediaId == mediaId);
    }

    // Misc
    public void RecalculateMediaScore(int mediaId)
    {
        var media = GetMediaById(mediaId);
        if (media is null) return;
        var ratings = Ratings.Where(r => r.MediaId == mediaId);
        media.Score = ratings.Any() ? Math.Round(ratings.Average(r => r.Stars), 2) : 0.0;
    }
}

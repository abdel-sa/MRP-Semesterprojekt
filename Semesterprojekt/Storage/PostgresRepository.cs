using Mrp.Server.Models;
using System.Collections.Concurrent;
using Npgsql;
using NpgsqlTypes;

namespace Mrp.Server.Storage;

public class PostgresRepository : IMrpRepository
{
    private readonly string _connectionString;

    public PostgresRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    // NOTE: For compatibility, we provide in-memory views of lists but prefer DB operations for add/get
    public List<User> Users => GetAllUsers().ToList();
    public List<Media> Media => GetAllMedia().ToList();
    public List<Rating> Ratings => GetAllRatings().ToList();
    public HashSet<(int userId, int mediaId)> Favorites => GetAllFavorites().ToHashSet();

    public ConcurrentDictionary<string, Token> Tokens { get; } = new();

    public int NextUserId() => throw new NotSupportedException("Use AddUser to persist to DB");
    public int NextMediaId() => throw new NotSupportedException("Use DB INSERT to get next id");
    public int NextRatingId() => throw new NotSupportedException("Use DB INSERT to get next id");

    // ========== USER OPERATIONS ==========

    public User AddUser(User user)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "INSERT INTO users (username, password_hash, email) VALUES (@username, @password_hash, @email) RETURNING id",
            conn
        );
        cmd.Parameters.AddWithValue("@username", user.Username);
        cmd.Parameters.AddWithValue("@password_hash", user.PasswordHash);
        cmd.Parameters.AddWithValue("@email", user.Email ?? (object)DBNull.Value);

        var id = cmd.ExecuteScalar();
        user.Id = Convert.ToInt32(id);
        return user;
    }

    public User? GetUserByUsername(string username)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT id, username, password_hash, email FROM users WHERE username = @username",
            conn
        );
        cmd.Parameters.AddWithValue("@username", username);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        return new User
        {
            Id = reader.GetInt32(0),
            Username = reader.GetString(1),
            PasswordHash = reader.GetString(2),
            Email = reader.IsDBNull(3) ? null : reader.GetString(3)
        };
    }

    // ========== TOKEN OPERATIONS ==========

    public Token IssueToken(User user)
    {
        var value = $"{user.Username}-{Guid.NewGuid()}";
        var t = new Token { Value = value, UserId = user.Id };

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "INSERT INTO tokens (value, user_id) VALUES (@value, @user_id)",
            conn
        );
        cmd.Parameters.AddWithValue("@value", t.Value);
        cmd.Parameters.AddWithValue("@user_id", t.UserId);
        cmd.ExecuteNonQuery();

        Tokens[value] = t;
        return t;
    }

    public bool TryGetToken(string value, out Token? token)
    {
        if (Tokens.TryGetValue(value, out token)) return true;

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT value, user_id, issued_at FROM tokens WHERE value = @value",
            conn
        );
        cmd.Parameters.AddWithValue("@value", value);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            token = null;
            return false;
        }

        token = new Token
        {
            Value = reader.GetString(0),
            UserId = reader.GetInt32(1),
            IssuedAt = reader.GetDateTime(2)
        };

        Tokens[value] = token;
        return true;
    }

    // ========== MEDIA OPERATIONS ==========

    public Media CreateMedia(Media media)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            @"INSERT INTO media (creator_user_id, title, description, media_type, release_year, age_restriction, genres, score)
              VALUES (@creator_user_id, @title, @description, @media_type, @release_year, @age_restriction, @genres, @score)
              RETURNING id",
            conn
        );
        
        cmd.Parameters.AddWithValue("@creator_user_id", media.CreatorUserId);
        cmd.Parameters.AddWithValue("@title", media.Title);
        cmd.Parameters.AddWithValue("@description", media.Description ?? "");
        cmd.Parameters.AddWithValue("@media_type", media.MediaType);
        cmd.Parameters.AddWithValue("@release_year", media.ReleaseYear);
        cmd.Parameters.AddWithValue("@age_restriction", media.AgeRestriction);
        cmd.Parameters.AddWithValue("@genres", NpgsqlDbType.Array | NpgsqlDbType.Text, media.Genres?.ToArray() ?? Array.Empty<string>());
        cmd.Parameters.AddWithValue("@score", media.Score);

        var id = cmd.ExecuteScalar();
        media.Id = Convert.ToInt32(id);
        return media;
    }

    public Media? GetMediaById(int id)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            @"SELECT id, creator_user_id, title, description, media_type, release_year, age_restriction, genres, score
              FROM media WHERE id = @id",
            conn
        );
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        return new Media
        {
            Id = reader.GetInt32(0),
            CreatorUserId = reader.GetInt32(1),
            Title = reader.GetString(2),
            Description = reader.GetString(3),
            MediaType = reader.GetString(4),
            ReleaseYear = reader.GetInt32(5),
            AgeRestriction = reader.GetInt32(6),
            Genres = reader.IsDBNull(7) ? new List<string>() : ((string[])reader.GetValue(7)).ToList(),
            Score = reader.GetDouble(8)
        };
    }

    public bool UpdateMedia(Media media)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            @"UPDATE media SET title = @title, description = @description, media_type = @media_type,
              release_year = @release_year, age_restriction = @age_restriction, genres = @genres, score = @score
              WHERE id = @id",
            conn
        );
        
        cmd.Parameters.AddWithValue("@title", media.Title);
        cmd.Parameters.AddWithValue("@description", media.Description ?? "");
        cmd.Parameters.AddWithValue("@media_type", media.MediaType);
        cmd.Parameters.AddWithValue("@release_year", media.ReleaseYear);
        cmd.Parameters.AddWithValue("@age_restriction", media.AgeRestriction);
        cmd.Parameters.AddWithValue("@genres", NpgsqlDbType.Array | NpgsqlDbType.Text, media.Genres?.ToArray() ?? Array.Empty<string>());
        cmd.Parameters.AddWithValue("@score", media.Score);
        cmd.Parameters.AddWithValue("@id", media.Id);

        return cmd.ExecuteNonQuery() > 0;
    }

    public bool DeleteMedia(int id)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();

        // Delete related favorites
        using (var cmd = new NpgsqlCommand("DELETE FROM favorites WHERE media_id = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        // Delete related ratings
        using (var cmd = new NpgsqlCommand("DELETE FROM ratings WHERE media_id = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        // Delete media
        using (var cmd = new NpgsqlCommand("DELETE FROM media WHERE id = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
    }

    // ========== RATING OPERATIONS ==========

    public Rating CreateRating(Rating rating)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            @"INSERT INTO ratings (media_id, user_id, stars, comment, is_confirmed, created_at, updated_at)
              VALUES (@media_id, @user_id, @stars, @comment, @is_confirmed, @created_at, @updated_at)
              RETURNING id",
            conn
        );
        
        cmd.Parameters.AddWithValue("@media_id", rating.MediaId);
        cmd.Parameters.AddWithValue("@user_id", rating.UserId);
        cmd.Parameters.AddWithValue("@stars", rating.Stars);
        cmd.Parameters.AddWithValue("@comment", rating.Comment ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@is_confirmed", rating.IsConfirmed);
        cmd.Parameters.AddWithValue("@created_at", rating.CreatedAt);
        cmd.Parameters.AddWithValue("@updated_at", rating.UpdatedAt ?? (object)DBNull.Value);

        var id = cmd.ExecuteScalar();
        rating.Id = Convert.ToInt32(id);
        
        RecalculateMediaScore(rating.MediaId);
        return rating;
    }

    public Rating? GetRatingById(int id)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            @"SELECT id, media_id, user_id, stars, comment, is_confirmed, created_at, updated_at
              FROM ratings WHERE id = @id",
            conn
        );
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        return new Rating
        {
            Id = reader.GetInt32(0),
            MediaId = reader.GetInt32(1),
            UserId = reader.GetInt32(2),
            Stars = reader.GetInt32(3),
            Comment = reader.IsDBNull(4) ? null : reader.GetString(4),
            IsConfirmed = reader.GetBoolean(5),
            CreatedAt = reader.GetDateTime(6),
            UpdatedAt = reader.IsDBNull(7) ? null : reader.GetDateTime(7)
        };
    }

    public bool UpdateRating(Rating rating)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            @"UPDATE ratings SET stars = @stars, comment = @comment, is_confirmed = @is_confirmed, updated_at = @updated_at
              WHERE id = @id",
            conn
        );
        
        cmd.Parameters.AddWithValue("@stars", rating.Stars);
        cmd.Parameters.AddWithValue("@comment", rating.Comment ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@is_confirmed", rating.IsConfirmed);
        cmd.Parameters.AddWithValue("@updated_at", rating.UpdatedAt ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@id", rating.Id);

        var result = cmd.ExecuteNonQuery() > 0;
        if (result)
        {
            RecalculateMediaScore(rating.MediaId);
        }
        return result;
    }

    // ========== FAVORITE OPERATIONS ==========

    public void AddFavorite(int userId, int mediaId)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "INSERT INTO favorites (user_id, media_id) VALUES (@user_id, @media_id) ON CONFLICT DO NOTHING",
            conn
        );
        cmd.Parameters.AddWithValue("@user_id", userId);
        cmd.Parameters.AddWithValue("@media_id", mediaId);
        cmd.ExecuteNonQuery();
    }

    public void RemoveFavorite(int userId, int mediaId)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "DELETE FROM favorites WHERE user_id = @user_id AND media_id = @media_id",
            conn
        );
        cmd.Parameters.AddWithValue("@user_id", userId);
        cmd.Parameters.AddWithValue("@media_id", mediaId);
        cmd.ExecuteNonQuery();
    }

    public void RemoveFavoritesByMedia(int mediaId)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "DELETE FROM favorites WHERE media_id = @media_id",
            conn
        );
        cmd.Parameters.AddWithValue("@media_id", mediaId);
        cmd.ExecuteNonQuery();
    }

    // ========== MISC ==========

    public void RecalculateMediaScore(int mediaId)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        
        // Get average score
        using var cmdAvg = new NpgsqlCommand(
            "SELECT AVG(stars) FROM ratings WHERE media_id = @media_id",
            conn
        );
        cmdAvg.Parameters.AddWithValue("@media_id", mediaId);
        
        var avgResult = cmdAvg.ExecuteScalar();
        var score = avgResult == DBNull.Value ? 0.0 : Math.Round(Convert.ToDouble(avgResult), 2);

        // Update media score
        using var cmdUpdate = new NpgsqlCommand(
            "UPDATE media SET score = @score WHERE id = @media_id",
            conn
        );
        cmdUpdate.Parameters.AddWithValue("@score", score);
        cmdUpdate.Parameters.AddWithValue("@media_id", mediaId);
        cmdUpdate.ExecuteNonQuery();
    }

    // ========== PRIVATE HELPER METHODS ==========

    private IEnumerable<User> GetAllUsers()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT id, username, password_hash, email FROM users",
            conn
        );
        using var reader = cmd.ExecuteReader();
        
        while (reader.Read())
        {
            yield return new User
            {
                Id = reader.GetInt32(0),
                Username = reader.GetString(1),
                PasswordHash = reader.GetString(2),
                Email = reader.IsDBNull(3) ? null : reader.GetString(3)
            };
        }
    }

    private IEnumerable<Media> GetAllMedia()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            @"SELECT id, creator_user_id, title, description, media_type, release_year, age_restriction, genres, score
              FROM media",
            conn
        );
        using var reader = cmd.ExecuteReader();
        
        while (reader.Read())
        {
            yield return new Media
            {
                Id = reader.GetInt32(0),
                CreatorUserId = reader.GetInt32(1),
                Title = reader.GetString(2),
                Description = reader.GetString(3),
                MediaType = reader.GetString(4),
                ReleaseYear = reader.GetInt32(5),
                AgeRestriction = reader.GetInt32(6),
                Genres = reader.IsDBNull(7) ? new List<string>() : ((string[])reader.GetValue(7)).ToList(),
                Score = reader.GetDouble(8)
            };
        }
    }

    private IEnumerable<Rating> GetAllRatings()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            @"SELECT id, media_id, user_id, stars, comment, is_confirmed, created_at, updated_at
              FROM ratings",
            conn
        );
        using var reader = cmd.ExecuteReader();
        
        while (reader.Read())
        {
            yield return new Rating
            {
                Id = reader.GetInt32(0),
                MediaId = reader.GetInt32(1),
                UserId = reader.GetInt32(2),
                Stars = reader.GetInt32(3),
                Comment = reader.IsDBNull(4) ? null : reader.GetString(4),
                IsConfirmed = reader.GetBoolean(5),
                CreatedAt = reader.GetDateTime(6),
                UpdatedAt = reader.IsDBNull(7) ? null : reader.GetDateTime(7)
            };
        }
    }

    private IEnumerable<(int userId, int mediaId)> GetAllFavorites()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT user_id, media_id FROM favorites",
            conn
        );
        using var reader = cmd.ExecuteReader();
        
        while (reader.Read())
        {
            yield return (reader.GetInt32(0), reader.GetInt32(1));
        }
    }
}

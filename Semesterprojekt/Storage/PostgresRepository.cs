using Mrp.Server.Models;
using System.Collections.Concurrent;
using Npgsql;
using NpgsqlTypes;

namespace Mrp.Server.Storage;

public class PostgresRepository : IMrpRepository
{
    private readonly string _connectionString;

    // Initialisiere Repository mit PostgreSQL Connection-String
    public PostgresRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    // Lädt alle Benutzer aus DB und gebe als List zurück
    public List<User> Users => GetAllUsers().ToList();
    // Lädt alle Medien aus DB und gebe als List zurück
    public List<Media> Media => GetAllMedia().ToList();
    // Lädt alle Bewertungen aus DB und gebe als List zurück
    public List<Rating> Ratings => GetAllRatings().ToList();
    // Lädt alle Favoriten aus DB und gebe als HashSet zurück
    public HashSet<(int userId, int mediaId)> Favorites => GetAllFavorites().ToHashSet();

    // In-Memory Cache für Tokens
    public ConcurrentDictionary<string, Token> Tokens { get; } = new();

    public int NextUserId() => throw new NotSupportedException("Use AddUser to persist to DB");
    public int NextMediaId() => throw new NotSupportedException("Use DB INSERT to get next id");
    public int NextRatingId() => throw new NotSupportedException("Use DB INSERT to get next id");

    // ========== USER OPERATIONS ==========

    // Füge neuen Benutzer zu DB hinzu und gebe mit generierter ID zurück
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

        var id = cmd.ExecuteScalar(); // Hole generierte ID von DB
        user.Id = Convert.ToInt32(id);
        return user;
    }

    // Suche Benutzer in DB nach Username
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
        if (!reader.Read()) return null; // Nicht gefunden

        // Erstelle User-Objekt aus DB-Zeile
        return new User
        {
            Id = reader.GetInt32(0),
            Username = reader.GetString(1),
            PasswordHash = reader.GetString(2),
            Email = reader.IsDBNull(3) ? null : reader.GetString(3)
        };
    }

    // ========== TOKEN OPERATIONS ==========

    // Generiere neuen Token für Benutzer und speichere in DB
    public Token IssueToken(User user)
    {
        var value = $"{user.Username}-{Guid.NewGuid()}"; // Erstelle eindeutigen Token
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

        Tokens[value] = t; // Cache Token in Memory
        return t;
    }

    // Suche Token in Cache oder DB
    public bool TryGetToken(string value, out Token? token)
    {
        if (Tokens.TryGetValue(value, out token)) return true; // Token im Cache gefunden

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
            return false; // Token nicht in DB gefunden
        }

        // Erstelle Token-Objekt aus DB-Zeile und cache ihn
        token = new Token
        {
            Value = reader.GetString(0),
            UserId = reader.GetInt32(1),
            IssuedAt = reader.GetDateTime(2)
        };

        Tokens[value] = token; // Speichere in Cache für zukünftige Zugriffe
        return true;
    }

    // ========== MEDIA OPERATIONS ==========

    // Erstelle neues Medium in DB und gebe mit generierter ID zurück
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
        cmd.Parameters.AddWithValue("@genres", NpgsqlDbType.Array | NpgsqlDbType.Text, media.Genres?.ToArray() ?? Array.Empty<string>()); // Genres als PostgreSQL Array
        cmd.Parameters.AddWithValue("@score", media.Score);

        var id = cmd.ExecuteScalar(); // Hole generierte ID von DB
        media.Id = Convert.ToInt32(id);
        return media;
    }

    // Suche Medium in DB nach ID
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
        if (!reader.Read()) return null; // Nicht gefunden

        // Erstelle Media-Objekt aus DB-Zeile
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

    // Aktualisiere Medium in DB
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
        cmd.Parameters.AddWithValue("@id", media.Id);

        return cmd.ExecuteNonQuery() > 0; // Gebe true zurück wenn Update erfolgreich
    }

    // Lösche Medium und alle zugehörigen Daten (Favoriten, Bewertungen)
    public bool DeleteMedia(int id)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();

        // Lösche zuerst alle Favoriten für dieses Medium
        using (var cmd = new NpgsqlCommand("DELETE FROM favorites WHERE media_id = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        // Lösche alle Bewertungen für dieses Medium
        using (var cmd = new NpgsqlCommand("DELETE FROM ratings WHERE media_id = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        // Lösche das Medium selbst
        using (var cmd = new NpgsqlCommand("DELETE FROM media WHERE id = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0; // Gebe true zurück wenn Löschung erfolgreich
        }
    }

    // ========== RATING OPERATIONS ==========

    // Erstelle neue Bewertung in DB und gebe mit generierter ID zurück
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

        var id = cmd.ExecuteScalar(); // Hole generierte ID von DB
        rating.Id = Convert.ToInt32(id);
        
        RecalculateMediaScore(rating.MediaId); // Neu-Berechne Media-Score
        return rating;
    }

    // Suche Bewertung in DB nach ID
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
        if (!reader.Read()) return null; // Nicht gefunden

        // Erstelle Rating-Objekt aus DB-Zeile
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

    // Aktualisiere Bewertung in DB und neu-berechne Media-Score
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

        var result = cmd.ExecuteNonQuery() > 0; // Gebe true zurück wenn Update erfolgreich
        if (result)
        {
            RecalculateMediaScore(rating.MediaId); // Neu-Berechne Media-Score nach Update
        }
        return result;
    }

    // ========== FAVORITE OPERATIONS ==========

    // Füge Favorit hinzu oder ignoriere wenn bereits vorhanden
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

    // Lösche einen Favorit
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

    // Lösche alle Favoriten für ein bestimmtes Medium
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

    // Berechne durchschnittliche Sternebewertung und aktualisiere Media-Score
    public void RecalculateMediaScore(int mediaId)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        
        // Berechne Durchschnitt aller Sternebewertungen für dieses Medium
        using var cmdAvg = new NpgsqlCommand(
            "SELECT AVG(stars) FROM ratings WHERE media_id = @media_id",
            conn
        );
        cmdAvg.Parameters.AddWithValue("@media_id", mediaId);
        
        var avgResult = cmdAvg.ExecuteScalar();
        var score = avgResult == DBNull.Value ? 0.0 : Math.Round(Convert.ToDouble(avgResult), 2); // 0.0 wenn keine Bewertungen

        // Speichere neue Score in DB
        using var cmdUpdate = new NpgsqlCommand(
            "UPDATE media SET score = @score WHERE id = @media_id",
            conn
        );
        cmdUpdate.Parameters.AddWithValue("@score", score);
        cmdUpdate.Parameters.AddWithValue("@media_id", mediaId);
        cmdUpdate.ExecuteNonQuery();
    }

    // ========== PRIVATE HELPER METHODS ==========

    // Lade alle Benutzer aus DB mit yield return
    private IEnumerable<User> GetAllUsers()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT id, username, password_hash, email FROM users",
            conn
        );
        using var reader = cmd.ExecuteReader();
        
        while (reader.Read()) // Iteriere über alle Zeilen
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

    // Lade alle Medien aus DB mit yield return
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
        
        while (reader.Read()) // Iteriere über alle Zeilen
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

    // Lade alle Bewertungen aus DB mit yield return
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
        
        while (reader.Read()) // Iteriere über alle Zeilen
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

    // Lade alle Favoriten aus DB mit yield return
    private IEnumerable<(int userId, int mediaId)> GetAllFavorites()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT user_id, media_id FROM favorites",
            conn
        );
        using var reader = cmd.ExecuteReader();
        
        while (reader.Read()) // Iteriere über alle Zeilen
        {
            yield return (reader.GetInt32(0), reader.GetInt32(1));
        }
    }
}

using NUnit.Framework;
using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Semesterprojekt.Test;


/// Unit Tests für Recommendation System - White Box Testing

[TestFixture]
public class RecommendationTests
{
    private IMrpRepository _store = null!;

    [SetUp]
    public void Setup()
    {
        _store = new InMemoryStore();
    }

    [Test]
    public void GetRecommendations_GenreBasedLogic_WorksCorrectly()
    {
        // Arrange: Genre-basierte Empfehlungslogik prüfen
        var user = new User { Id = 1, Username = "testuser", PasswordHash = "hash" };
        _store.Users.Add(user);

        var actionMovie1 = _store.CreateMedia(new Media
        {
            Title = "Action Movie 1",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2020,
            AgeRestriction = 12,
            Genres = new List<string> { "action", "thriller" },
            Score = 4.2
        });

        var actionMovie2 = _store.CreateMedia(new Media
        {
            Title = "Action Movie 2",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2021,
            AgeRestriction = 16,
            Genres = new List<string> { "action", "adventure" },
            Score = 4.7
        });

        var comedyMovie = _store.CreateMedia(new Media
        {
            Title = "Comedy Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2022,
            AgeRestriction = 6,
            Genres = new List<string> { "comedy" },
            Score = 3.8
        });

        // User bewertet Action-Film
        _store.CreateRating(new Rating { MediaId = actionMovie1.Id, UserId = user.Id, Stars = 5 });

        // Act: Recommendation-Logik

        // Alle Bewertungen des Users holen
        var ratedMediaIds = _store.Ratings
            .Where(r => r.UserId == user.Id)
            .Select(r => r.MediaId)
            .Distinct()
            .ToList();

        // Alle Bewertungen des Users holen & das bevorzugte Genre durch Häufigkeit bestimmen
        var favGenre = _store.Media
            .Where(m => ratedMediaIds.Contains(m.Id))
            .SelectMany(m => m.Genres ?? new List<string>())
            .GroupBy(g => g, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefault();

        // Alle Medien im Lieblingsgenre auswählen, die der User noch nicht bewertet hat
        var recommendations = _store.Media
            .Where(m => (m.Genres ?? new List<string>()).Contains(favGenre!, StringComparer.OrdinalIgnoreCase)
                     && !ratedMediaIds.Contains(m.Id))
            .OrderByDescending(m => m.Score)
            .Take(5) // Die Top 5 als Empfehlungen zurückgeben
            .ToList();

        // Assert
        Assert.That(favGenre, Is.EqualTo("action").IgnoreCase);
        Assert.That(recommendations.Count, Is.EqualTo(1));
        Assert.That(recommendations[0].Title, Is.EqualTo("Action Movie 2"));
    }

    [Test]
    public void GetRecommendations_NoRatings_ReturnsTopScored()
    {
        // Arrange
        var user = new User { Id = 1, Username = "testuser", PasswordHash = "hash" };
        _store.Users.Add(user);

        _store.CreateMedia(new Media { Title = "Low Score", MediaType = "movie", CreatorUserId = 1, ReleaseYear = 2020, AgeRestriction = 12, Score = 2.5 });
        _store.CreateMedia(new Media { Title = "High Score", MediaType = "movie", CreatorUserId = 1, ReleaseYear = 2021, AgeRestriction = 12, Score = 4.8 });

        // Act - Wenn keine Ratings, zeige Top-bewertete
        var recommendations = _store.Media.OrderByDescending(m => m.Score).Take(5).ToList();

        // Assert
        Assert.That(recommendations[0].Title, Is.EqualTo("High Score"));
        Assert.That(recommendations[0].Score, Is.EqualTo(4.8));
    }

    [Test]
    public void GetRecommendations_ExcludesAlreadyRated()
    {
        // Arrange
        var user = new User { Id = 1, Username = "testuser", PasswordHash = "hash" };
        _store.Users.Add(user);

        var action1 = _store.CreateMedia(new Media { Title = "Action 1", MediaType = "movie", CreatorUserId = 1, ReleaseYear = 2020, AgeRestriction = 12, Genres = new List<string> { "action" }, Score = 4.0 });
        var action2 = _store.CreateMedia(new Media { Title = "Action 2", MediaType = "movie", CreatorUserId = 1, ReleaseYear = 2021, AgeRestriction = 12, Genres = new List<string> { "action" }, Score = 4.5 });

        // User hat Action 1 bereits bewertet
        _store.CreateRating(new Rating { MediaId = action1.Id, UserId = user.Id, Stars = 5 });

        // Act
        var ratedMediaIds = _store.Ratings.Where(r => r.UserId == user.Id).Select(r => r.MediaId).ToList();
        var recommendations = _store.Media
            .Where(m => m.Genres.Contains("action") && !ratedMediaIds.Contains(m.Id))
            .ToList();

        // Assert
        Assert.That(recommendations.Count, Is.EqualTo(1));
        Assert.That(recommendations[0].Title, Is.EqualTo("Action 2"));
    }
}

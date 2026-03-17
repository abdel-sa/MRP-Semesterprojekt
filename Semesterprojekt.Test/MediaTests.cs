using NUnit.Framework;
using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Semesterprojekt.Test;


/// Unit Tests für Media - CRUD Operations & Search

[TestFixture]
public class MediaTests
{
    private IMrpRepository _store = null!;

    [SetUp]
    public void Setup()
    {
        _store = new InMemoryStore();
    }

    [Test]
    public void RecalculateMediaScore_WithRatings_ReturnsAverage()
    {
        // Arrange
        var media = _store.CreateMedia(new Media
        {
            Title = "Test Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2020,
            AgeRestriction = 12
        });
        _store.CreateRating(new Rating { MediaId = media.Id, UserId = 1, Stars = 4 });
        _store.CreateRating(new Rating { MediaId = media.Id, UserId = 2, Stars = 5 });

        // Act
        _store.RecalculateMediaScore(media.Id);

        // Assert
        var result = _store.GetMediaById(media.Id);
        Assert.That(result!.Score, Is.EqualTo(4.5));
    }

    [Test]
    public void RecalculateMediaScore_WithNoRatings_ReturnsZero()
    {
        // Arrange
        var media = _store.CreateMedia(new Media
        {
            Title = "Test Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2020,
            AgeRestriction = 12
        });

        // Act
        _store.RecalculateMediaScore(media.Id);

        // Assert
        var result = _store.GetMediaById(media.Id);
        Assert.That(result!.Score, Is.EqualTo(0.0));
    }

    [Test]
    public void RecalculateMediaScore_WithOneRating_ReturnsSameScore()
    {
        // Arrange
        var media = _store.CreateMedia(new Media
        {
            Title = "Test Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2020,
            AgeRestriction = 12
        });
        _store.CreateRating(new Rating { MediaId = media.Id, UserId = 1, Stars = 5 });

        // Act
        _store.RecalculateMediaScore(media.Id);

        // Assert
        var result = _store.GetMediaById(media.Id);
        Assert.That(result!.Score, Is.EqualTo(5.0));
    }

    [Test]
    public void SearchByTitle_PartialMatch_ReturnsMatchingMedia()
    {
        // Arrange
        _store.CreateMedia(new Media { Title = "The Matrix", MediaType = "movie", CreatorUserId = 1, ReleaseYear = 1999, AgeRestriction = 16 });
        _store.CreateMedia(new Media { Title = "Matrix Reloaded", MediaType = "movie", CreatorUserId = 1, ReleaseYear = 2003, AgeRestriction = 16 });
        _store.CreateMedia(new Media { Title = "Finding Nemo", MediaType = "movie", CreatorUserId = 1, ReleaseYear = 2003, AgeRestriction = 0 });

        // Act
        var results = _store.Media.Where(m => m.Title.ToLowerInvariant().Contains("matrix")).ToList();

        // Assert
        Assert.That(results.Count, Is.EqualTo(2));
    }

    [Test]
    public void SearchByGenre_ReturnsMatchingMedia()
    {
        // Arrange
        _store.CreateMedia(new Media { Title = "Action 1", MediaType = "movie", CreatorUserId = 1, ReleaseYear = 2020, AgeRestriction = 12, Genres = new List<string> { "action" } });
        _store.CreateMedia(new Media { Title = "Drama 1", MediaType = "movie", CreatorUserId = 1, ReleaseYear = 2020, AgeRestriction = 12, Genres = new List<string> { "drama" } });

        // Act
        var results = _store.Media.Where(m => m.Genres.Contains("action", StringComparer.OrdinalIgnoreCase)).ToList();

        // Assert
        Assert.That(results.Count, Is.EqualTo(1));
    }

    [Test]
    public void CreateMedia_WithValidData_CreatesSuccessfully()
    {
        // Arrange & Act
        var media = _store.CreateMedia(new Media
        {
            Title = "New Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2024,
            AgeRestriction = 12
        });

        // Assert
        Assert.That(media.Id, Is.GreaterThan(0));
        Assert.That(media.Title, Is.EqualTo("New Movie"));
    }

    [Test]
    public void DeleteMedia_ExistingMedia_DeletesSuccessfully()
    {
        // Arrange
        var media = _store.CreateMedia(new Media
        {
            Title = "To Delete",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2020,
            AgeRestriction = 12
        });

        // Act
        var success = _store.DeleteMedia(media.Id);

        // Assert
        Assert.That(success, Is.True);
        Assert.That(_store.GetMediaById(media.Id), Is.Null);
    }
}

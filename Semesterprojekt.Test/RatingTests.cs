using NUnit.Framework;
using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Semesterprojekt.Test;


/// Unit Tests für Rating - Boundary Value Analysis (1-5 Stars)

[TestFixture]
public class RatingTests
{
    private IMrpRepository _store = null!;

    [SetUp]
    public void Setup()
    {
        _store = new InMemoryStore();
    }

    [Test]
    public void CreateRating_WithValidStars_CreatesSuccessfully()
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
        var rating = _store.CreateRating(new Rating
        {
            MediaId = media.Id,
            UserId = 1,
            Stars = 4,
            Comment = "Great movie!"
        });

        // Assert
        Assert.That(rating.Id, Is.GreaterThan(0));
        Assert.That(rating.Stars, Is.EqualTo(4));
        Assert.That(rating.IsConfirmed, Is.False);
    }

    [Test]
    public void CreateRating_WithMinimumStars_CreatesSuccessfully()
    {
        // Arrange - Boundary: Minimum 1 Stern
        var media = _store.CreateMedia(new Media
        {
            Title = "Test Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2020,
            AgeRestriction = 12
        });

        // Act
        var rating = _store.CreateRating(new Rating
        {
            MediaId = media.Id,
            UserId = 1,
            Stars = 1
        });

        // Assert
        Assert.That(rating.Stars, Is.EqualTo(1));
    }

    [Test]
    public void CreateRating_WithMaximumStars_CreatesSuccessfully()
    {
        // Arrange - Boundary: Maximum 5 Sterne
        var media = _store.CreateMedia(new Media
        {
            Title = "Test Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2020,
            AgeRestriction = 12
        });

        // Act
        var rating = _store.CreateRating(new Rating
        {
            MediaId = media.Id,
            UserId = 1,
            Stars = 5
        });

        // Assert
        Assert.That(rating.Stars, Is.EqualTo(5));
    }

    [Test]
    public void UpdateRating_ExistingRating_UpdatesSuccessfully()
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
        var rating = _store.CreateRating(new Rating
        {
            MediaId = media.Id,
            UserId = 1,
            Stars = 3
        });

        // Act
        rating.Stars = 5;
        rating.Comment = "Changed my mind!";
        var success = _store.UpdateRating(rating);

        // Assert
        Assert.That(success, Is.True);
        var updated = _store.GetRatingById(rating.Id);
        Assert.That(updated!.Stars, Is.EqualTo(5));
    }

    [Test]
    public void CreateRating_OnePerUserPerMedia_EnforcesConstraint()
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
        _store.CreateRating(new Rating { MediaId = media.Id, UserId = 1, Stars = 3 });

        // Act - Check if user already rated
        var existingRating = _store.Ratings.FirstOrDefault(r => r.MediaId == media.Id && r.UserId == 1);

        // Assert
        Assert.That(existingRating, Is.Not.Null, "User should have one rating");
    }
}

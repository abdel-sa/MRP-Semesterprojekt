using NUnit.Framework;
using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Semesterprojekt.Test;

/// Unit Tests für Favorites

[TestFixture]
public class FavoritesTests
{
    private IMrpRepository _store = null!;

    [SetUp]
    public void Setup()
    {
        _store = new InMemoryStore();
    }

    [Test]
    public void AddFavorite_ValidMediaAndUser_AddsSuccessfully()
    {
        // Arrange
        var user = new User { Id = 1, Username = "testuser", PasswordHash = "hash" };
        _store.Users.Add(user);
        var media = _store.CreateMedia(new Media
        {
            Title = "Test Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2020,
            AgeRestriction = 12
        });

        // Act
        _store.AddFavorite(user.Id, media.Id);

        // Assert
        Assert.That(_store.Favorites.Contains((user.Id, media.Id)), Is.True);
    }

    [Test]
    public void RemoveFavorite_ExistingFavorite_RemovesSuccessfully()
    {
        // Arrange
        var user = new User { Id = 1, Username = "testuser", PasswordHash = "hash" };
        _store.Users.Add(user);
        var media = _store.CreateMedia(new Media
        {
            Title = "Test Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2020,
            AgeRestriction = 12
        });
        _store.AddFavorite(user.Id, media.Id);

        // Act
        _store.RemoveFavorite(user.Id, media.Id);

        // Assert
        Assert.That(_store.Favorites.Contains((user.Id, media.Id)), Is.False);
    }

    [Test]
    public void RemoveFavoritesByMedia_DeletedMedia_RemovesAllFavorites()
    {
        // Arrange
        var user1 = new User { Id = 1, Username = "user1", PasswordHash = "hash" };
        var user2 = new User { Id = 2, Username = "user2", PasswordHash = "hash" };
        _store.Users.Add(user1);
        _store.Users.Add(user2);
        
        var media = _store.CreateMedia(new Media { Title = "Popular Movie", MediaType = "movie", CreatorUserId = 1, ReleaseYear = 2020, AgeRestriction = 12 });
        _store.AddFavorite(user1.Id, media.Id);
        _store.AddFavorite(user2.Id, media.Id);

        // Act
        _store.RemoveFavoritesByMedia(media.Id);

        // Assert
        Assert.That(_store.Favorites.Any(f => f.mediaId == media.Id), Is.False);
    }
}
using NUnit.Framework;
using Mrp.Server.Models;
using Mrp.Server.Storage;

namespace Semesterprojekt.Test;

/// Unit Tests für Leaderboard System
/// Testet Top 10 Users (by Likes) und Top 10 Media (by Score)
[TestFixture]
public class LeaderboardTests
{
    private IMrpRepository _store = null!;

    [SetUp]
    public void Setup()
    {
        _store = new InMemoryStore();
    }

    [Test]
    public void GetTopMedia_OrdersByScoreAndRatings()
    {
        // Arrange - Create media with different scores
        var highScore = _store.CreateMedia(new Media
        {
            Title = "High Score Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2023,
            AgeRestriction = 12,
            Score = 4.8
        });

        var midScore = _store.CreateMedia(new Media
        {
            Title = "Mid Score Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2023,
            AgeRestriction = 12,
            Score = 3.5
        });

        var lowScore = _store.CreateMedia(new Media
        {
            Title = "Low Score Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2023,
            AgeRestriction = 12,
            Score = 2.1
        });

        // Add some ratings
        _store.CreateRating(new Rating { MediaId = highScore.Id, UserId = 1, Stars = 5 });
        _store.CreateRating(new Rating { MediaId = highScore.Id, UserId = 2, Stars = 5 });
        _store.CreateRating(new Rating { MediaId = midScore.Id, UserId = 1, Stars = 3 });

        // Act - Get top media (ordered by score)
        var topMedia = _store.Media
            .Select(m => new
            {
                id = m.Id,
                title = m.Title,
                score = m.Score,
                ratings = _store.Ratings.Count(r => r.MediaId == m.Id)
            })
            .OrderByDescending(x => x.score)
            .ThenByDescending(x => x.ratings)
            .Take(10)
            .ToList();

        // Assert
        Assert.That(topMedia.Count, Is.EqualTo(3));
        Assert.That(topMedia[0].title, Is.EqualTo("High Score Movie"), "Highest score should be first");
        Assert.That(topMedia[0].score, Is.EqualTo(4.8));
        Assert.That(topMedia[^1].title, Is.EqualTo("Low Score Movie"), "Lowest score should be last");
    }

    [Test]
    public void GetTopUsers_OrdersByLikesAndRatingCount()
    {
        // Arrange - Create users
        var user1 = new User { Id = 1, Username = "ActiveUser", PasswordHash = "hash" };
        var user2 = new User { Id = 2, Username = "PopularUser", PasswordHash = "hash" };
        var user3 = new User { Id = 3, Username = "NewUser", PasswordHash = "hash" };
        _store.Users.Add(user1);
        _store.Users.Add(user2);
        _store.Users.Add(user3);

        var media = _store.CreateMedia(new Media
        {
            Title = "Test Movie",
            MediaType = "movie",
            CreatorUserId = 1,
            ReleaseYear = 2023,
            AgeRestriction = 12
        });

        // User1: 3 ratings, no likes
        var r1 = _store.CreateRating(new Rating { MediaId = media.Id, UserId = user1.Id, Stars = 4 });
        var r2 = _store.CreateRating(new Rating { MediaId = media.Id, UserId = user1.Id, Stars = 5 });
        var r3 = _store.CreateRating(new Rating { MediaId = media.Id, UserId = user1.Id, Stars = 3 });

        // User2: 1 rating, 2 likes (more popular)
        var r4 = _store.CreateRating(new Rating { MediaId = media.Id, UserId = user2.Id, Stars = 5 });
        r4.LikedBy.Add(10); // Simulated likes
        r4.LikedBy.Add(11);
        _store.UpdateRating(r4);

        // Act - Get top users (ordered by likes, then rating count)
        var topUsers = _store.Users
            .Select(u =>
            {
                var userRatings = _store.Ratings.Where(r => r.UserId == u.Id).ToList();
                var likes = userRatings.Sum(r => r.LikedBy.Count);
                var count = userRatings.Count;
                return new
                {
                    id = u.Id,
                    username = u.Username,
                    ratingsCount = count,
                    likesReceived = likes
                };
            })
            .OrderByDescending(x => x.likesReceived)
            .ThenByDescending(x => x.ratingsCount)
            .Take(10)
            .ToList();

        // Assert
        Assert.That(topUsers[0].username, Is.EqualTo("PopularUser"), "User with most likes should be first");
        Assert.That(topUsers[0].likesReceived, Is.EqualTo(2));
        Assert.That(topUsers[1].username, Is.EqualTo("ActiveUser"), "User with most ratings should be second");
        Assert.That(topUsers[1].ratingsCount, Is.EqualTo(3));
    }

    [Test]
    public void GetLeaderboard_LimitToTop10()
    {
        // Arrange - Create 15 media entries
        for (int i = 1; i <= 15; i++)
        {
            _store.CreateMedia(new Media
            {
                Title = $"Movie {i}",
                MediaType = "movie",
                CreatorUserId = 1,
                ReleaseYear = 2023,
                AgeRestriction = 12,
                Score = 5.0 - (i * 0.1) // Descending scores
            });
        }

        // Act - Get top 10
        var topMedia = _store.Media
            .OrderByDescending(m => m.Score)
            .Take(10)
            .ToList();

        // Assert
        Assert.That(topMedia.Count, Is.EqualTo(10), "Should limit to top 10");
        Assert.That(topMedia[0].Title, Is.EqualTo("Movie 1"));
        Assert.That(topMedia[^1].Title, Is.EqualTo("Movie 10"));
    }
}

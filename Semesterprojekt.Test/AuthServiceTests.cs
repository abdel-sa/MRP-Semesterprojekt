using NUnit.Framework;
using Mrp.Server.Models;
using Mrp.Server.Storage;
using Semesterprojekt.Services;

namespace Semesterprojekt.Test;


/// Unit Tests für AuthService - Boundary Value Analysis

[TestFixture]
public class AuthServiceTests
{
    private IMrpRepository _store = null!;
    private AuthService _authService = null!;

    [SetUp]
    public void Setup()
    {
        // Arrange: Test-Repository und AuthService initialisieren
        _store = new InMemoryStore();
        _authService = new AuthService(_store);
    }

    [Test]
    public void ValidateBearer_WithValidToken_ReturnsUser()
    {
        // Arrange
        var user = new User { Id = 1, Username = "testuser", PasswordHash = "hash" };
        _store.Users.Add(user);
        var token = _store.IssueToken(user);

        // Act
        var result = _authService.ValidateBearer($"Bearer {token.Value}");

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Username, Is.EqualTo("testuser"));
    }

    [Test]
    public void ValidateBearer_WithInvalidToken_ReturnsNull()
    {
        // Arrange
        var user = new User { Id = 1, Username = "testuser", PasswordHash = "hash" };
        _store.Users.Add(user);

        // Act - Token existiert nicht im Store
        var result = _authService.ValidateBearer("Bearer invalid-token-xyz");

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public void ValidateBearer_WithNullAuthHeader_ReturnsNull()
    {
        // Act
        var result = _authService.ValidateBearer(null);

        // Assert
        Assert.That(result, Is.Null);
    }
}

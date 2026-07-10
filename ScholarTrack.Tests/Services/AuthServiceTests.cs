using Moq;
using ScholarTrack.Application.DTOs.Auth;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Application.Services;
using ScholarTrack.Domain.Exceptions;

namespace ScholarTrack.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(_tokenService.Object);
    }

    [Fact]
    public async Task LoginAsync_WithValidAdminCredentials_ReturnsTokenWithAdminRole()
    {
        var expiry = DateTime.UtcNow.AddHours(1);
        _tokenService.Setup(t => t.GenerateToken("admin", "Admin")).Returns(("fake-jwt-token", expiry));

        var response = await _sut.LoginAsync(new LoginRequest("admin", "Admin@123"), CancellationToken.None);

        Assert.Equal("fake-jwt-token", response.Token);
        Assert.Equal("admin", response.Username);
        Assert.Equal("Admin", response.Role);
        Assert.Equal(expiry, response.ExpiresAtUtc);
    }

    [Fact]
    public async Task LoginAsync_WithValidTeacherCredentials_ReturnsTokenWithTeacherRole()
    {
        _tokenService.Setup(t => t.GenerateToken("teacher", "Teacher"))
            .Returns(("fake-jwt-token", DateTime.UtcNow.AddHours(1)));

        var response = await _sut.LoginAsync(new LoginRequest("teacher", "Teacher@123"), CancellationToken.None);

        Assert.Equal("Teacher", response.Role);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ThrowsInvalidCredentialsExceptionAndDoesNotIssueToken()
    {
        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _sut.LoginAsync(new LoginRequest("admin", "wrong-password"), CancellationToken.None));

        _tokenService.Verify(t => t.GenerateToken(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownUsername_ThrowsInvalidCredentialsException()
    {
        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _sut.LoginAsync(new LoginRequest("nonexistent", "whatever"), CancellationToken.None));
    }
}

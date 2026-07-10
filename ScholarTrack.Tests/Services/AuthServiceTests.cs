using Moq;
using ScholarTrack.Application.DTOs.Auth;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Application.Services;
using ScholarTrack.Domain.Errors;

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

        var result = await _sut.LoginAsync(new LoginRequest("admin", "Admin@123"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("fake-jwt-token", result.Value.Token);
        Assert.Equal("admin", result.Value.Username);
        Assert.Equal("Admin", result.Value.Role);
        Assert.Equal(expiry, result.Value.ExpiresAtUtc);
    }

    [Fact]
    public async Task LoginAsync_WithValidTeacherCredentials_ReturnsTokenWithTeacherRole()
    {
        _tokenService.Setup(t => t.GenerateToken("teacher", "Teacher"))
            .Returns(("fake-jwt-token", DateTime.UtcNow.AddHours(1)));

        var result = await _sut.LoginAsync(new LoginRequest("teacher", "Teacher@123"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Teacher", result.Value.Role);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ReturnsInvalidCredentialsErrorAndDoesNotIssueToken()
    {
        var result = await _sut.LoginAsync(new LoginRequest("admin", "wrong-password"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Unauthorized, result.Error.Type);
        _tokenService.Verify(t => t.GenerateToken(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownUsername_ReturnsInvalidCredentialsError()
    {
        var result = await _sut.LoginAsync(new LoginRequest("nonexistent", "whatever"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Unauthorized, result.Error.Type);
    }
}

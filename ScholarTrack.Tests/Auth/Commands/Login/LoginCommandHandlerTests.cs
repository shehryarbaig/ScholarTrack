using Moq;
using ScholarTrack.Application.Auth.Commands.Login;
using ScholarTrack.Application.DTOs.Auth;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Tests.Auth.Commands.Login;

public class LoginCommandHandlerTests
{
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly LoginCommandHandler _sut;

    public LoginCommandHandlerTests()
    {
        _sut = new LoginCommandHandler(_tokenService.Object);
    }

    [Fact]
    public async Task Handle_WithValidAdminCredentials_ReturnsTokenWithAdminRole()
    {
        var expiry = DateTime.UtcNow.AddHours(1);
        _tokenService.Setup(t => t.GenerateToken("admin", "Admin")).Returns(("fake-jwt-token", expiry));

        var result = await _sut.Handle(new LoginCommand(new LoginRequest("admin", "Admin@123")), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("fake-jwt-token", result.Value.Token);
        Assert.Equal("admin", result.Value.Username);
        Assert.Equal("Admin", result.Value.Role);
        Assert.Equal(expiry, result.Value.ExpiresAtUtc);
    }

    [Fact]
    public async Task Handle_WithValidTeacherCredentials_ReturnsTokenWithTeacherRole()
    {
        _tokenService.Setup(t => t.GenerateToken("teacher", "Teacher"))
            .Returns(("fake-jwt-token", DateTime.UtcNow.AddHours(1)));

        var result = await _sut.Handle(new LoginCommand(new LoginRequest("teacher", "Teacher@123")), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Teacher", result.Value.Role);
    }

    [Fact]
    public async Task Handle_WithWrongPassword_ReturnsInvalidCredentialsErrorAndDoesNotIssueToken()
    {
        var result = await _sut.Handle(new LoginCommand(new LoginRequest("admin", "wrong-password")), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Unauthorized, result.Error.Type);
        _tokenService.Verify(t => t.GenerateToken(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WithUnknownUsername_ReturnsInvalidCredentialsError()
    {
        var result = await _sut.Handle(new LoginCommand(new LoginRequest("nonexistent", "whatever")), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Unauthorized, result.Error.Type);
    }
}

using ScholarTrack.Application.DTOs.Auth;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Exceptions;

namespace ScholarTrack.Application.Services;

public class AuthService : IAuthService
{
    // Mock user store: the assignment asks for a "mock login endpoint," not real user
    // management. A production system would replace this with a Users table, hashed
    // passwords, and a real credential check — not a hardcoded list.
    private static readonly (string Username, string Password, string Role)[] MockUsers =
    [
        ("admin", "Admin@123", "Admin"),
        ("teacher", "Teacher@123", "Teacher")
    ];

    private readonly ITokenService _tokenService;

    public AuthService(ITokenService tokenService)
    {
        _tokenService = tokenService;
    }

    public Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = Array.Find(MockUsers, u =>
            u.Username == request.Username && u.Password == request.Password);

        if (user == default)
        {
            throw new InvalidCredentialsException();
        }

        var (token, expiresAtUtc) = _tokenService.GenerateToken(user.Username, user.Role);

        return Task.FromResult(new LoginResponse(token, expiresAtUtc, user.Username, user.Role));
    }
}

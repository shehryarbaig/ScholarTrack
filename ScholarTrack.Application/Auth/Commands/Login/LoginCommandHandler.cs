using CSharpFunctionalExtensions;
using MediatR;
using ScholarTrack.Application.DTOs.Auth;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Auth.Commands.Login;

public class LoginCommandHandler : IRequestHandler<LoginCommand, Result<LoginResponse, DomainError>>
{
    // Mock user store: the assignment asks for a "mock login endpoint," not real user
    // management. A production system would replace this with a Users table and a real
    // credential check — not a hardcoded list. Passwords are still BCrypt-hashed rather
    // than plaintext, since even a mock store shouldn't compare passwords in the clear.
    private static readonly (string Username, string PasswordHash, string Role)[] MockUsers =
    [
        ("admin", "$2a$11$hLKYsVaVq1fqULGI5.QWDesUSI8sfexYyGSeC1flDJ/s7Gwa1p7fO", "Admin"),
        ("teacher", "$2a$11$EaFemrgTDtYWshY7D6QwG.doTvhxvFTbaJPHMBD.g8yI6j.uAznQ2", "Teacher")
    ];

    private readonly ITokenService _tokenService;

    public LoginCommandHandler(ITokenService tokenService)
    {
        _tokenService = tokenService;
    }

    public Task<Result<LoginResponse, DomainError>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var user = Array.Find(MockUsers, u => u.Username == request.Username);

        var result = Result.Success<LoginRequest, DomainError>(request)
            .Ensure(_ => user != default && BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash),
                DomainErrors.Auth.InvalidCredentials())
            .Map(_ =>
            {
                var (token, expiresAtUtc) = _tokenService.GenerateToken(user.Username, user.Role);
                return new LoginResponse(token, expiresAtUtc, user.Username, user.Role);
            });

        return Task.FromResult(result);
    }
}

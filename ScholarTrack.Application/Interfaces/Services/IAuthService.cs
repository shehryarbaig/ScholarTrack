using CSharpFunctionalExtensions;
using ScholarTrack.Application.DTOs.Auth;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Interfaces.Services;

public interface IAuthService
{
    Task<Result<LoginResponse, DomainError>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}

using ScholarTrack.Application.DTOs.Auth;

namespace ScholarTrack.Application.Interfaces.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}

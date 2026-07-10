namespace ScholarTrack.Application.Interfaces.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(string username, string role);
}

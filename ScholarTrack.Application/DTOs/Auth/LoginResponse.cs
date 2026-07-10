namespace ScholarTrack.Application.DTOs.Auth;

public record LoginResponse(string Token, DateTime ExpiresAtUtc, string Username, string Role);

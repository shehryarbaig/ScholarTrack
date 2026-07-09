namespace ScholarTrack.Application.DTOs.Attendance;

public record GuardianNotificationResult(Guid StudentId, string StudentName, bool Success, string? ErrorMessage);

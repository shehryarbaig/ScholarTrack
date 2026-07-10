namespace ScholarTrack.Application.DTOs.Attendance;

public record GuardianNotificationRequest(Guid StudentId, string StudentName, DateOnly Date);

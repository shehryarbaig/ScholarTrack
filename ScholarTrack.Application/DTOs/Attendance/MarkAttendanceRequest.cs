using ScholarTrack.Domain.Enums;

namespace ScholarTrack.Application.DTOs.Attendance;

public record MarkAttendanceRequest(
    Guid StudentId,
    DateOnly Date,
    AttendanceStatus Status,
    string? Remarks);

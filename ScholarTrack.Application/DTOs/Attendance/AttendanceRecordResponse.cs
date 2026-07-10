using ScholarTrack.Domain.Enums;

namespace ScholarTrack.Application.DTOs.Attendance;

public record AttendanceRecordResponse(
    Guid Id,
    Guid StudentId,
    DateOnly Date,
    AttendanceStatus Status,
    string? Remarks);

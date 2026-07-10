using ScholarTrack.Domain.Enums;

namespace ScholarTrack.Application.DTOs.Attendance;

public record UpdateAttendanceRequest(
    AttendanceStatus Status,
    string? Remarks);

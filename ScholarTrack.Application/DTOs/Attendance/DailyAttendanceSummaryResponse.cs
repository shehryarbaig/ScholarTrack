namespace ScholarTrack.Application.DTOs.Attendance;

public record DailyAttendanceSummaryResponse(
    DateOnly Date,
    int TotalPresent,
    int TotalAbsent,
    int TotalLate,
    int TotalExcused);

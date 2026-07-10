using ScholarTrack.Application.DTOs.Attendance;

namespace ScholarTrack.Application.Interfaces.Services;

public interface IAttendanceService
{
    Task<AttendanceRecordResponse> MarkAttendanceAsync(MarkAttendanceRequest request, CancellationToken cancellationToken);

    Task<AttendanceRecordResponse> UpdateAttendanceAsync(Guid id, UpdateAttendanceRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<AttendanceRecordResponse>> GetStudentAttendanceHistoryAsync(
        Guid studentId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);

    Task<DailyAttendanceSummaryResponse> GetDailySummaryAsync(DateOnly date, CancellationToken cancellationToken);

    Task<NotifyAbsenteesResponse> NotifyAbsenteesAsync(DateOnly date, CancellationToken cancellationToken);
}

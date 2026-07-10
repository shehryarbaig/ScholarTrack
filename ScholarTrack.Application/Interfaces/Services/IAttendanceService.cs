using CSharpFunctionalExtensions;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Interfaces.Services;

public interface IAttendanceService
{
    Task<Result<AttendanceRecordResponse, DomainError>> MarkAttendanceAsync(MarkAttendanceRequest request, CancellationToken cancellationToken);

    Task<Result<AttendanceRecordResponse, DomainError>> UpdateAttendanceAsync(Guid id, UpdateAttendanceRequest request, CancellationToken cancellationToken);

    Task<Result<IReadOnlyList<AttendanceRecordResponse>, DomainError>> GetStudentAttendanceHistoryAsync(
        Guid studentId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);

    Task<DailyAttendanceSummaryResponse> GetDailySummaryAsync(DateOnly date, CancellationToken cancellationToken);

    Task<NotifyAbsenteesResponse> NotifyAbsenteesAsync(DateOnly date, CancellationToken cancellationToken);
}

using MediatR;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Domain.Enums;

namespace ScholarTrack.Application.Attendance.Queries.GetDailySummary;

public class GetDailySummaryQueryHandler : IRequestHandler<GetDailySummaryQuery, DailyAttendanceSummaryResponse>
{
    private readonly IAttendanceRepository _attendanceRepository;

    public GetDailySummaryQueryHandler(IAttendanceRepository attendanceRepository)
    {
        _attendanceRepository = attendanceRepository;
    }

    public async Task<DailyAttendanceSummaryResponse> Handle(GetDailySummaryQuery query, CancellationToken cancellationToken)
    {
        var records = await _attendanceRepository.GetByDateAsync(query.Date, cancellationToken);

        var totalPresent = records.Count(r => r.Status == AttendanceStatus.Present);
        var totalAbsent = records.Count(r => r.Status == AttendanceStatus.Absent);
        var totalLate = records.Count(r => r.Status == AttendanceStatus.Late);
        var totalExcused = records.Count(r => r.Status == AttendanceStatus.Excused);

        return new DailyAttendanceSummaryResponse(query.Date, totalPresent, totalAbsent, totalLate, totalExcused);
    }
}

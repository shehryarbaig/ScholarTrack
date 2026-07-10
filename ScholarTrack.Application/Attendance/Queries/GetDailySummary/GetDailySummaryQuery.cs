using MediatR;
using ScholarTrack.Application.DTOs.Attendance;

namespace ScholarTrack.Application.Attendance.Queries.GetDailySummary;

public sealed record GetDailySummaryQuery(DateOnly Date) : IRequest<DailyAttendanceSummaryResponse>;

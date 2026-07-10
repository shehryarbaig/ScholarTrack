using CSharpFunctionalExtensions;
using MediatR;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Attendance.Queries.GetStudentAttendanceHistory;

public sealed record GetStudentAttendanceHistoryQuery(Guid StudentId, DateOnly StartDate, DateOnly EndDate)
    : IRequest<Result<IReadOnlyList<AttendanceRecordResponse>, DomainError>>;

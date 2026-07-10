using CSharpFunctionalExtensions;
using MediatR;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Attendance.Queries.GetStudentAttendanceHistory;

public class GetStudentAttendanceHistoryQueryHandler
    : IRequestHandler<GetStudentAttendanceHistoryQuery, Result<IReadOnlyList<AttendanceRecordResponse>, DomainError>>
{
    private readonly IStudentRepository _studentRepository;
    private readonly IAttendanceRepository _attendanceRepository;

    public GetStudentAttendanceHistoryQueryHandler(IStudentRepository studentRepository, IAttendanceRepository attendanceRepository)
    {
        _studentRepository = studentRepository;
        _attendanceRepository = attendanceRepository;
    }

    public async Task<Result<IReadOnlyList<AttendanceRecordResponse>, DomainError>> Handle(
        GetStudentAttendanceHistoryQuery query, CancellationToken cancellationToken)
    {
        return await Result.Success<Guid, DomainError>(query.StudentId)
            .Ensure(async id => await _studentRepository.GetByIdAsync(id, cancellationToken) is not null,
                DomainErrors.Attendance.StudentNotFound(query.StudentId))
            .Map(async id => (IReadOnlyList<AttendanceRecordResponse>)(await _attendanceRepository
                .GetByStudentAndDateRangeAsync(id, query.StartDate, query.EndDate, cancellationToken)).Select(ToResponse).ToList());
    }

    private static AttendanceRecordResponse ToResponse(AttendanceRecord record) =>
        new(record.Id, record.StudentId, record.Date, record.Status, record.Remarks);
}

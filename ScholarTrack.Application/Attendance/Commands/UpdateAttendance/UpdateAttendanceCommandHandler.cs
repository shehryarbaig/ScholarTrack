using CSharpFunctionalExtensions;
using MediatR;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Attendance.Commands.UpdateAttendance;

public class UpdateAttendanceCommandHandler : IRequestHandler<UpdateAttendanceCommand, Result<AttendanceRecordResponse, DomainError>>
{
    private readonly IAttendanceRepository _attendanceRepository;

    public UpdateAttendanceCommandHandler(IAttendanceRepository attendanceRepository)
    {
        _attendanceRepository = attendanceRepository;
    }

    public async Task<Result<AttendanceRecordResponse, DomainError>> Handle(UpdateAttendanceCommand command, CancellationToken cancellationToken)
    {
        return await Result.Success<Guid, DomainError>(command.Id)
            .Bind(async recordId => await _attendanceRepository.GetByIdAsync(recordId, cancellationToken) is { } record
                ? Result.Success<AttendanceRecord, DomainError>(record)
                : Result.Failure<AttendanceRecord, DomainError>(DomainErrors.Attendance.RecordNotFound(recordId)))
            .Tap(r =>
            {
                r.Status = command.Request.Status;
                r.Remarks = command.Request.Remarks;
            })
            .Tap(async r => await _attendanceRepository.UpdateAsync(r, cancellationToken))
            .Map(r => ToResponse(r));
    }

    private static AttendanceRecordResponse ToResponse(AttendanceRecord record) =>
        new(record.Id, record.StudentId, record.Date, record.Status, record.Remarks);
}

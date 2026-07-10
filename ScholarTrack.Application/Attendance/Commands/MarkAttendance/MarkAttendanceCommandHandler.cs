using CSharpFunctionalExtensions;
using MediatR;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Attendance.Commands.MarkAttendance;

public class MarkAttendanceCommandHandler : IRequestHandler<MarkAttendanceCommand, Result<AttendanceRecordResponse, DomainError>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ITenantService _tenantService;

    public MarkAttendanceCommandHandler(
        IAttendanceRepository attendanceRepository, IStudentRepository studentRepository, ITenantService tenantService)
    {
        _attendanceRepository = attendanceRepository;
        _studentRepository = studentRepository;
        _tenantService = tenantService;
    }

    public async Task<Result<AttendanceRecordResponse, DomainError>> Handle(MarkAttendanceCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        return await Result.Success<MarkAttendanceRequest, DomainError>(request)
            .Ensure(async req => await _studentRepository.GetByIdAsync(req.StudentId, cancellationToken) is not null,
                DomainErrors.Attendance.StudentNotFound(request.StudentId))
            .Ensure(async req => await _attendanceRepository.GetByStudentAndDateAsync(req.StudentId, req.Date, cancellationToken) is null,
                DomainErrors.Attendance.DuplicateRecord(request.StudentId, request.Date))
            .Map(req => CreateAttendanceRecordEntity(req))
            .Tap(async record => await _attendanceRepository.AddAsync(record, cancellationToken))
            .Map(record => ToResponse(record));
    }

    private AttendanceRecord CreateAttendanceRecordEntity(MarkAttendanceRequest request) => new()
    {
        Id = Guid.NewGuid(),
        SchoolId = _tenantService.SchoolId,
        StudentId = request.StudentId,
        Date = request.Date,
        Status = request.Status,
        Remarks = request.Remarks
    };

    private static AttendanceRecordResponse ToResponse(AttendanceRecord record) =>
        new(record.Id, record.StudentId, record.Date, record.Status, record.Remarks);
}

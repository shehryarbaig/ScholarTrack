using CSharpFunctionalExtensions;
using MediatR;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Attendance.Commands.UpdateAttendance;

public sealed record UpdateAttendanceCommand(Guid Id, UpdateAttendanceRequest Request) : IRequest<Result<AttendanceRecordResponse, DomainError>>;

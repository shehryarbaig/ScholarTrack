using CSharpFunctionalExtensions;
using MediatR;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Attendance.Commands.MarkAttendance;

public sealed record MarkAttendanceCommand(MarkAttendanceRequest Request) : IRequest<Result<AttendanceRecordResponse, DomainError>>;

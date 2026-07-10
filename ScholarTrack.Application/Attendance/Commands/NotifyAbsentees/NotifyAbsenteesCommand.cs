using MediatR;
using ScholarTrack.Application.DTOs.Attendance;

namespace ScholarTrack.Application.Attendance.Commands.NotifyAbsentees;

public sealed record NotifyAbsenteesCommand(DateOnly Date) : IRequest<NotifyAbsenteesResponse>;

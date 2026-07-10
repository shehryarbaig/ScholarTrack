using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScholarTrack.Api.Extensions;
using ScholarTrack.Application.Attendance.Commands.MarkAttendance;
using ScholarTrack.Application.Attendance.Commands.NotifyAbsentees;
using ScholarTrack.Application.Attendance.Commands.UpdateAttendance;
using ScholarTrack.Application.Attendance.Queries.GetDailySummary;
using ScholarTrack.Application.Attendance.Queries.GetStudentAttendanceHistory;
using ScholarTrack.Application.DTOs.Attendance;

namespace ScholarTrack.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/attendance")]
[Authorize(Roles = "Admin,Teacher")]
public class AttendanceController : ControllerBase
{
    private readonly IMediator _mediator;

    public AttendanceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("mark")]
    public async Task<IActionResult> Mark(MarkAttendanceRequest request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new MarkAttendanceCommand(request), cancellationToken);
        return result.ToActionResult(HttpContext, record => CreatedAtAction(nameof(Update), new { id = record.Id }, record));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateAttendanceRequest request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateAttendanceCommand(id, request), cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpGet("student/{studentId:guid}")]
    public async Task<IActionResult> GetHistory(
        Guid studentId, [FromQuery] DateOnly startDate, [FromQuery] DateOnly endDate, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetStudentAttendanceHistoryQuery(studentId, startDate, endDate), cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpGet("daily-summary")]
    public async Task<IActionResult> GetDailySummary([FromQuery] DateOnly date, CancellationToken cancellationToken)
    {
        var summary = await _mediator.Send(new GetDailySummaryQuery(date), cancellationToken);
        return Ok(summary);
    }

    [HttpPost("notify-absentees")]
    public async Task<IActionResult> NotifyAbsentees([FromQuery] DateOnly date, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new NotifyAbsenteesCommand(date), cancellationToken);
        return Ok(result);
    }
}

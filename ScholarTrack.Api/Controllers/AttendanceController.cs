using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Services;

namespace ScholarTrack.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/attendance")]
[Authorize(Roles = "Admin,Teacher")]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;

    public AttendanceController(IAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    [HttpPost("mark")]
    public async Task<IActionResult> Mark(MarkAttendanceRequest request, CancellationToken cancellationToken)
    {
        var record = await _attendanceService.MarkAttendanceAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Update), new { id = record.Id }, record);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateAttendanceRequest request, CancellationToken cancellationToken)
    {
        var record = await _attendanceService.UpdateAttendanceAsync(id, request, cancellationToken);
        return Ok(record);
    }

    [HttpGet("student/{studentId:guid}")]
    public async Task<IActionResult> GetHistory(
        Guid studentId, [FromQuery] DateOnly startDate, [FromQuery] DateOnly endDate, CancellationToken cancellationToken)
    {
        var records = await _attendanceService.GetStudentAttendanceHistoryAsync(studentId, startDate, endDate, cancellationToken);
        return Ok(records);
    }

    [HttpGet("daily-summary")]
    public async Task<IActionResult> GetDailySummary([FromQuery] DateOnly date, CancellationToken cancellationToken)
    {
        var summary = await _attendanceService.GetDailySummaryAsync(date, cancellationToken);
        return Ok(summary);
    }

    [HttpPost("notify-absentees")]
    public async Task<IActionResult> NotifyAbsentees([FromQuery] DateOnly date, CancellationToken cancellationToken)
    {
        var result = await _attendanceService.NotifyAbsenteesAsync(date, cancellationToken);
        return Ok(result);
    }
}

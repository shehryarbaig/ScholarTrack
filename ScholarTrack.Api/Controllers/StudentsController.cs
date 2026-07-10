using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScholarTrack.Api.Extensions;
using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Application.DTOs.Students;
using ScholarTrack.Application.Interfaces.Services;

namespace ScholarTrack.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/students")]
[Authorize(Roles = "Admin")]
public class StudentsController : ControllerBase
{
    private readonly IStudentService _studentService;

    public StudentsController(IStudentService studentService)
    {
        _studentService = studentService;
    }

    [HttpPost]
    public async Task<IActionResult> Register(CreateStudentRequest request, CancellationToken cancellationToken)
    {
        var result = await _studentService.RegisterStudentAsync(request, cancellationToken);
        return result.ToActionResult(HttpContext, student => CreatedAtAction(nameof(GetAll), student));
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PagedRequest request, CancellationToken cancellationToken)
    {
        var students = await _studentService.GetAllStudentsAsync(request, cancellationToken);
        return Ok(students);
    }
}

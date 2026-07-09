using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScholarTrack.Application.DTOs.Students;
using ScholarTrack.Application.Interfaces;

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
        var student = await _studentService.RegisterStudentAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAll), student);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var students = await _studentService.GetAllStudentsAsync(cancellationToken);
        return Ok(students);
    }
}

using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScholarTrack.Api.Extensions;
using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Application.DTOs.Students;
using ScholarTrack.Application.Students.Commands.RegisterStudent;
using ScholarTrack.Application.Students.Queries.GetAllStudents;

namespace ScholarTrack.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/students")]
[Authorize(Roles = "Admin")]
public class StudentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public StudentsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<IActionResult> Register(CreateStudentRequest request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new RegisterStudentCommand(request), cancellationToken);
        return result.ToActionResult(HttpContext, student => CreatedAtAction(nameof(GetAll), student));
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PagedRequest request, CancellationToken cancellationToken)
    {
        var students = await _mediator.Send(new GetAllStudentsQuery(request), cancellationToken);
        return Ok(students);
    }
}

using CSharpFunctionalExtensions;
using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Application.DTOs.Students;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Services;

public class StudentService : IStudentService
{
    private readonly IStudentRepository _studentRepository;
    private readonly ITenantService _tenantService;

    public StudentService(IStudentRepository studentRepository, ITenantService tenantService)
    {
        _studentRepository = studentRepository;
        _tenantService = tenantService;
    }

    public async Task<Result<StudentResponse, DomainError>> RegisterStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken)
    {
        return await Result.Success<CreateStudentRequest, DomainError>(request)
            .Ensure(async req => !await _studentRepository.ExistsByRollNumberAsync(req.RollNumber, cancellationToken),
                DomainErrors.Student.DuplicateRollNumber(request.RollNumber))
            .Map(req => CreateStudentEntity(req))
            .Tap(async student => await _studentRepository.AddAsync(student, cancellationToken))
            .Map(student => ToResponse(student));
    }

    public async Task<PagedResponse<StudentResponse>> GetAllStudentsAsync(PagedRequest request, CancellationToken cancellationToken)
    {
        var students = await _studentRepository.GetAllAsync(request, cancellationToken);
        return new PagedResponse<StudentResponse>(
            students.Items.Select(ToResponse).ToList(), students.PageNumber, students.PageSize, students.TotalCount);
    }

    private Student CreateStudentEntity(CreateStudentRequest request) => new()
    {
        Id = Guid.NewGuid(),
        SchoolId = _tenantService.SchoolId,
        FirstName = request.FirstName,
        LastName = request.LastName,
        RollNumber = request.RollNumber,
        GradeLevel = request.GradeLevel
    };

    private static StudentResponse ToResponse(Student student) =>
        new(student.Id, student.FirstName, student.LastName, student.RollNumber, student.GradeLevel);
}

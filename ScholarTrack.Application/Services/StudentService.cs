using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Application.DTOs.Students;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Exceptions;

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

    public async Task<StudentResponse> RegisterStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken)
    {
        var rollNumberTaken = await _studentRepository.ExistsByRollNumberAsync(request.RollNumber, cancellationToken);
        if (rollNumberTaken)
        {
            throw new DuplicateRollNumberException(request.RollNumber);
        }

        var student = new Student
        {
            Id = Guid.NewGuid(),
            SchoolId = _tenantService.SchoolId,
            FirstName = request.FirstName,
            LastName = request.LastName,
            RollNumber = request.RollNumber,
            GradeLevel = request.GradeLevel
        };

        await _studentRepository.AddAsync(student, cancellationToken);

        return ToResponse(student);
    }

    public async Task<PagedResponse<StudentResponse>> GetAllStudentsAsync(PagedRequest request, CancellationToken cancellationToken)
    {
        var students = await _studentRepository.GetAllAsync(request, cancellationToken);
        return new PagedResponse<StudentResponse>(
            students.Items.Select(ToResponse).ToList(), students.PageNumber, students.PageSize, students.TotalCount);
    }

    private static StudentResponse ToResponse(Student student) =>
        new(student.Id, student.FirstName, student.LastName, student.RollNumber, student.GradeLevel);
}

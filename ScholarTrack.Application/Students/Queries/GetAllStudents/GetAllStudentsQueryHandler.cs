using MediatR;
using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Application.DTOs.Students;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Domain.Entities;

namespace ScholarTrack.Application.Students.Queries.GetAllStudents;

public class GetAllStudentsQueryHandler : IRequestHandler<GetAllStudentsQuery, PagedResponse<StudentResponse>>
{
    private readonly IStudentRepository _studentRepository;

    public GetAllStudentsQueryHandler(IStudentRepository studentRepository)
    {
        _studentRepository = studentRepository;
    }

    public async Task<PagedResponse<StudentResponse>> Handle(GetAllStudentsQuery query, CancellationToken cancellationToken)
    {
        var students = await _studentRepository.GetAllAsync(query.Request, cancellationToken);
        return new PagedResponse<StudentResponse>(
            students.Items.Select(ToResponse).ToList(), students.PageNumber, students.PageSize, students.TotalCount);
    }

    private static StudentResponse ToResponse(Student student) =>
        new(student.Id, student.FirstName, student.LastName, student.RollNumber, student.GradeLevel);
}

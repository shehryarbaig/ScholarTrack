using Moq;
using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Students.Queries.GetAllStudents;
using ScholarTrack.Domain.Entities;

namespace ScholarTrack.Tests.Students.Queries.GetAllStudents;

public class GetAllStudentsQueryHandlerTests
{
    private static readonly Guid SchoolId = Guid.NewGuid();

    private readonly Mock<IStudentRepository> _studentRepository = new();
    private readonly GetAllStudentsQueryHandler _sut;

    public GetAllStudentsQueryHandlerTests()
    {
        _sut = new GetAllStudentsQueryHandler(_studentRepository.Object);
    }

    [Fact]
    public async Task Handle_ReturnsAllStudentsMappedToResponses()
    {
        var students = new List<Student>
        {
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, FirstName = "A", LastName = "B", RollNumber = "STU-2026-0001", GradeLevel = "10th Grade" },
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, FirstName = "C", LastName = "D", RollNumber = "STU-2026-0002", GradeLevel = "11th Grade" }
        };
        _studentRepository.Setup(r => r.GetAllAsync(It.IsAny<PagedRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResponse<Student>(students, PageNumber: 1, PageSize: 20, TotalCount: 2));

        var result = await _sut.Handle(new GetAllStudentsQuery(new PagedRequest()), CancellationToken.None);

        Assert.Equal(2, result.Items.Count);
        Assert.Equal(2, result.TotalCount);
        Assert.Contains(result.Items, s => s.RollNumber == "STU-2026-0001");
        Assert.Contains(result.Items, s => s.RollNumber == "STU-2026-0002");
    }

    [Fact]
    public async Task Handle_WhenNoStudents_ReturnsEmptyList()
    {
        _studentRepository.Setup(r => r.GetAllAsync(It.IsAny<PagedRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResponse<Student>(new List<Student>(), PageNumber: 1, PageSize: 20, TotalCount: 0));

        var result = await _sut.Handle(new GetAllStudentsQuery(new PagedRequest()), CancellationToken.None);

        Assert.Empty(result.Items);
    }
}

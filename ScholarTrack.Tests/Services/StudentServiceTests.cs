using Moq;
using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Application.DTOs.Students;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Application.Services;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Tests.Services;

public class StudentServiceTests
{
    private static readonly Guid SchoolId = Guid.NewGuid();

    private readonly Mock<IStudentRepository> _studentRepository = new();
    private readonly Mock<ITenantService> _tenantService = new();
    private readonly StudentService _sut;

    public StudentServiceTests()
    {
        _tenantService.Setup(t => t.SchoolId).Returns(SchoolId);
        _sut = new StudentService(_studentRepository.Object, _tenantService.Object);
    }

    [Fact]
    public async Task RegisterStudentAsync_WhenRollNumberIsUnique_SavesStudentStampedWithCurrentSchoolId()
    {
        _studentRepository.Setup(r => r.ExistsByRollNumberAsync("STU-2026-0001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var request = new CreateStudentRequest("John", "Doe", "STU-2026-0001", "10th Grade");

        var result = await _sut.RegisterStudentAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("John", result.Value.FirstName);
        Assert.Equal("STU-2026-0001", result.Value.RollNumber);
        _studentRepository.Verify(r => r.AddAsync(
            It.Is<Student>(s => s.SchoolId == SchoolId && s.RollNumber == "STU-2026-0001"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterStudentAsync_WhenRollNumberAlreadyExists_ReturnsDuplicateRollNumberErrorAndDoesNotSave()
    {
        _studentRepository.Setup(r => r.ExistsByRollNumberAsync("STU-2026-0001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateStudentRequest("John", "Doe", "STU-2026-0001", "10th Grade");

        var result = await _sut.RegisterStudentAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Conflict, result.Error.Type);
        _studentRepository.Verify(r => r.AddAsync(It.IsAny<Student>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAllStudentsAsync_ReturnsAllStudentsMappedToResponses()
    {
        var students = new List<Student>
        {
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, FirstName = "A", LastName = "B", RollNumber = "STU-2026-0001", GradeLevel = "10th Grade" },
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, FirstName = "C", LastName = "D", RollNumber = "STU-2026-0002", GradeLevel = "11th Grade" }
        };
        _studentRepository.Setup(r => r.GetAllAsync(It.IsAny<PagedRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResponse<Student>(students, PageNumber: 1, PageSize: 20, TotalCount: 2));

        var result = await _sut.GetAllStudentsAsync(new PagedRequest(), CancellationToken.None);

        Assert.Equal(2, result.Items.Count);
        Assert.Equal(2, result.TotalCount);
        Assert.Contains(result.Items, s => s.RollNumber == "STU-2026-0001");
        Assert.Contains(result.Items, s => s.RollNumber == "STU-2026-0002");
    }

    [Fact]
    public async Task GetAllStudentsAsync_WhenNoStudents_ReturnsEmptyList()
    {
        _studentRepository.Setup(r => r.GetAllAsync(It.IsAny<PagedRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResponse<Student>(new List<Student>(), PageNumber: 1, PageSize: 20, TotalCount: 0));

        var result = await _sut.GetAllStudentsAsync(new PagedRequest(), CancellationToken.None);

        Assert.Empty(result.Items);
    }
}

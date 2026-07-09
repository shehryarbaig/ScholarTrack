using Moq;
using ScholarTrack.Application.DTOs.Students;
using ScholarTrack.Application.Interfaces;
using ScholarTrack.Application.Services;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Exceptions;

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

        var response = await _sut.RegisterStudentAsync(request, CancellationToken.None);

        Assert.Equal("John", response.FirstName);
        Assert.Equal("STU-2026-0001", response.RollNumber);
        _studentRepository.Verify(r => r.AddAsync(
            It.Is<Student>(s => s.SchoolId == SchoolId && s.RollNumber == "STU-2026-0001"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterStudentAsync_WhenRollNumberAlreadyExists_ThrowsDuplicateRollNumberExceptionAndDoesNotSave()
    {
        _studentRepository.Setup(r => r.ExistsByRollNumberAsync("STU-2026-0001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateStudentRequest("John", "Doe", "STU-2026-0001", "10th Grade");

        await Assert.ThrowsAsync<DuplicateRollNumberException>(
            () => _sut.RegisterStudentAsync(request, CancellationToken.None));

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
        _studentRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(students);

        var result = await _sut.GetAllStudentsAsync(CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, s => s.RollNumber == "STU-2026-0001");
        Assert.Contains(result, s => s.RollNumber == "STU-2026-0002");
    }

    [Fact]
    public async Task GetAllStudentsAsync_WhenNoStudents_ReturnsEmptyList()
    {
        _studentRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<Student>());

        var result = await _sut.GetAllStudentsAsync(CancellationToken.None);

        Assert.Empty(result);
    }
}

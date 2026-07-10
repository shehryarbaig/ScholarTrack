using Moq;
using ScholarTrack.Application.DTOs.Students;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Application.Students.Commands.RegisterStudent;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Tests.Students.Commands.RegisterStudent;

public class RegisterStudentCommandHandlerTests
{
    private static readonly Guid SchoolId = Guid.NewGuid();

    private readonly Mock<IStudentRepository> _studentRepository = new();
    private readonly Mock<ITenantService> _tenantService = new();
    private readonly RegisterStudentCommandHandler _sut;

    public RegisterStudentCommandHandlerTests()
    {
        _tenantService.Setup(t => t.SchoolId).Returns(SchoolId);
        _sut = new RegisterStudentCommandHandler(_studentRepository.Object, _tenantService.Object);
    }

    [Fact]
    public async Task Handle_WhenRollNumberIsUnique_SavesStudentStampedWithCurrentSchoolId()
    {
        _studentRepository.Setup(r => r.ExistsByRollNumberAsync("STU-2026-0001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var request = new CreateStudentRequest("John", "Doe", "STU-2026-0001", "10th Grade");

        var result = await _sut.Handle(new RegisterStudentCommand(request), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("John", result.Value.FirstName);
        Assert.Equal("STU-2026-0001", result.Value.RollNumber);
        _studentRepository.Verify(r => r.AddAsync(
            It.Is<Student>(s => s.SchoolId == SchoolId && s.RollNumber == "STU-2026-0001"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenRollNumberAlreadyExists_ReturnsDuplicateRollNumberErrorAndDoesNotSave()
    {
        _studentRepository.Setup(r => r.ExistsByRollNumberAsync("STU-2026-0001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateStudentRequest("John", "Doe", "STU-2026-0001", "10th Grade");

        var result = await _sut.Handle(new RegisterStudentCommand(request), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Conflict, result.Error.Type);
        _studentRepository.Verify(r => r.AddAsync(It.IsAny<Student>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}

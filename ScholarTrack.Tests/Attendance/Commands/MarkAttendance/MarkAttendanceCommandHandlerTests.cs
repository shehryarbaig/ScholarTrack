using Moq;
using ScholarTrack.Application.Attendance.Commands.MarkAttendance;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Enums;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Tests.Attendance.Commands.MarkAttendance;

public class MarkAttendanceCommandHandlerTests
{
    private static readonly Guid SchoolId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();

    private readonly Mock<IAttendanceRepository> _attendanceRepository = new();
    private readonly Mock<IStudentRepository> _studentRepository = new();
    private readonly Mock<ITenantService> _tenantService = new();
    private readonly MarkAttendanceCommandHandler _sut;

    public MarkAttendanceCommandHandlerTests()
    {
        _tenantService.Setup(t => t.SchoolId).Returns(SchoolId);
        _sut = new MarkAttendanceCommandHandler(_attendanceRepository.Object, _studentRepository.Object, _tenantService.Object);
    }

    private static Student ExistingStudent() => new()
    {
        Id = StudentId,
        SchoolId = SchoolId,
        FirstName = "John",
        LastName = "Doe",
        RollNumber = "STU-2026-0001",
        GradeLevel = "10th Grade"
    };

    [Fact]
    public async Task Handle_WhenStudentDoesNotExist_ReturnsStudentNotFoundErrorAndDoesNotSave()
    {
        _studentRepository.Setup(r => r.GetByIdAsync(StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Student?)null);

        var request = new MarkAttendanceRequest(StudentId, new DateOnly(2026, 7, 8), AttendanceStatus.Present, null);

        var result = await _sut.Handle(new MarkAttendanceCommand(request), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.NotFound, result.Error.Type);
        _attendanceRepository.Verify(r => r.AddAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenRecordAlreadyExistsForSameStudentAndDate_ReturnsDuplicateRecordErrorAndDoesNotSave()
    {
        var date = new DateOnly(2026, 7, 8);
        _studentRepository.Setup(r => r.GetByIdAsync(StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ExistingStudent());
        _attendanceRepository.Setup(r => r.GetByStudentAndDateAsync(StudentId, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AttendanceRecord
            {
                Id = Guid.NewGuid(),
                SchoolId = SchoolId,
                StudentId = StudentId,
                Date = date,
                Status = AttendanceStatus.Present
            });

        var request = new MarkAttendanceRequest(StudentId, date, AttendanceStatus.Absent, null);

        var result = await _sut.Handle(new MarkAttendanceCommand(request), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Conflict, result.Error.Type);
        _attendanceRepository.Verify(r => r.AddAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenValid_SavesRecordStampedWithCurrentSchoolId()
    {
        var date = new DateOnly(2026, 7, 8);
        _studentRepository.Setup(r => r.GetByIdAsync(StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ExistingStudent());
        _attendanceRepository.Setup(r => r.GetByStudentAndDateAsync(StudentId, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AttendanceRecord?)null);

        var request = new MarkAttendanceRequest(StudentId, date, AttendanceStatus.Present, "On time");

        var result = await _sut.Handle(new MarkAttendanceCommand(request), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(StudentId, result.Value.StudentId);
        Assert.Equal(AttendanceStatus.Present, result.Value.Status);
        _attendanceRepository.Verify(r => r.AddAsync(
            It.Is<AttendanceRecord>(a => a.SchoolId == SchoolId && a.StudentId == StudentId && a.Status == AttendanceStatus.Present),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}

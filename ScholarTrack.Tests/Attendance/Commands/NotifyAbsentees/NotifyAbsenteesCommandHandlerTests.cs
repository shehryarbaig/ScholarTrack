using Moq;
using ScholarTrack.Application.Attendance.Commands.NotifyAbsentees;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Enums;

namespace ScholarTrack.Tests.Attendance.Commands.NotifyAbsentees;

public class NotifyAbsenteesCommandHandlerTests
{
    private static readonly Guid SchoolId = Guid.NewGuid();

    private readonly Mock<IAttendanceRepository> _attendanceRepository = new();
    private readonly Mock<IStudentRepository> _studentRepository = new();
    private readonly Mock<IGuardianNotificationService> _guardianNotificationService = new();
    private readonly NotifyAbsenteesCommandHandler _sut;

    public NotifyAbsenteesCommandHandlerTests()
    {
        _sut = new NotifyAbsenteesCommandHandler(
            _attendanceRepository.Object, _studentRepository.Object, _guardianNotificationService.Object);
    }

    [Fact]
    public async Task Handle_WhenNoAbsentRecords_ReturnsZeroCountsAndCallsNoNotifications()
    {
        var date = new DateOnly(2026, 7, 8);
        _attendanceRepository.Setup(r => r.GetByDateAsync(date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AttendanceRecord>
            {
                new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = Guid.NewGuid(), Date = date, Status = AttendanceStatus.Present }
            });

        var result = await _sut.Handle(new NotifyAbsenteesCommand(date), CancellationToken.None);

        Assert.Equal(0, result.TotalAbsent);
        Assert.Empty(result.Results);
        _guardianNotificationService.Verify(
            n => n.NotifyAbsenceAsync(It.IsAny<GuardianNotificationRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_NotifiesEveryAbsentStudentAndAggregatesSuccessAndFailure()
    {
        var date = new DateOnly(2026, 7, 8);
        var studentA = new Student { Id = Guid.NewGuid(), SchoolId = SchoolId, FirstName = "A", LastName = "One", RollNumber = "STU-2026-0001", GradeLevel = "10th Grade" };
        var studentB = new Student { Id = Guid.NewGuid(), SchoolId = SchoolId, FirstName = "B", LastName = "Two", RollNumber = "STU-2026-0002", GradeLevel = "10th Grade" };

        _attendanceRepository.Setup(r => r.GetByDateAsync(date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AttendanceRecord>
            {
                new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = studentA.Id, Date = date, Status = AttendanceStatus.Absent },
                new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = studentB.Id, Date = date, Status = AttendanceStatus.Absent }
            });
        _studentRepository.Setup(r => r.GetByIdsAsync(
                It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(studentA.Id) && ids.Contains(studentB.Id)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Student> { studentA, studentB });

        _guardianNotificationService.Setup(n => n.NotifyAbsenceAsync(
                new GuardianNotificationRequest(studentA.Id, "A One", date), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _guardianNotificationService.Setup(n => n.NotifyAbsenceAsync(
                new GuardianNotificationRequest(studentB.Id, "B Two", date), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _sut.Handle(new NotifyAbsenteesCommand(date), CancellationToken.None);

        Assert.Equal(2, result.TotalAbsent);
        Assert.Equal(1, result.NotifiedSuccessfully);
        Assert.Equal(1, result.Failed);
        Assert.Contains(result.Results, r => r.StudentId == studentA.Id && r.Success);
        Assert.Contains(result.Results, r => r.StudentId == studentB.Id && !r.Success);
    }
}

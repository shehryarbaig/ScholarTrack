using Moq;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Application.Services;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Enums;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Tests.Services;

public class AttendanceServiceTests
{
    private static readonly Guid SchoolId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();

    private readonly Mock<IAttendanceRepository> _attendanceRepository = new();
    private readonly Mock<IStudentRepository> _studentRepository = new();
    private readonly Mock<ITenantService> _tenantService = new();
    private readonly Mock<IGuardianNotificationService> _guardianNotificationService = new();
    private readonly AttendanceService _sut;

    public AttendanceServiceTests()
    {
        _tenantService.Setup(t => t.SchoolId).Returns(SchoolId);
        _sut = new AttendanceService(
            _attendanceRepository.Object, _studentRepository.Object, _tenantService.Object, _guardianNotificationService.Object);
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
    public async Task MarkAttendanceAsync_WhenStudentDoesNotExist_ReturnsStudentNotFoundErrorAndDoesNotSave()
    {
        _studentRepository.Setup(r => r.GetByIdAsync(StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Student?)null);

        var request = new MarkAttendanceRequest(StudentId, new DateOnly(2026, 7, 8), AttendanceStatus.Present, null);

        var result = await _sut.MarkAttendanceAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.NotFound, result.Error.Type);
        _attendanceRepository.Verify(r => r.AddAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MarkAttendanceAsync_WhenRecordAlreadyExistsForSameStudentAndDate_ReturnsDuplicateRecordErrorAndDoesNotSave()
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

        var result = await _sut.MarkAttendanceAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Conflict, result.Error.Type);
        _attendanceRepository.Verify(r => r.AddAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MarkAttendanceAsync_WhenValid_SavesRecordStampedWithCurrentSchoolId()
    {
        var date = new DateOnly(2026, 7, 8);
        _studentRepository.Setup(r => r.GetByIdAsync(StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ExistingStudent());
        _attendanceRepository.Setup(r => r.GetByStudentAndDateAsync(StudentId, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AttendanceRecord?)null);

        var request = new MarkAttendanceRequest(StudentId, date, AttendanceStatus.Present, "On time");

        var result = await _sut.MarkAttendanceAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(StudentId, result.Value.StudentId);
        Assert.Equal(AttendanceStatus.Present, result.Value.Status);
        _attendanceRepository.Verify(r => r.AddAsync(
            It.Is<AttendanceRecord>(a => a.SchoolId == SchoolId && a.StudentId == StudentId && a.Status == AttendanceStatus.Present),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAttendanceAsync_WhenRecordDoesNotExist_ReturnsRecordNotFoundError()
    {
        var id = Guid.NewGuid();
        _attendanceRepository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AttendanceRecord?)null);

        var request = new UpdateAttendanceRequest(AttendanceStatus.Excused, "Doctor note");

        var result = await _sut.UpdateAttendanceAsync(id, request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task UpdateAttendanceAsync_WhenRecordExists_UpdatesStatusAndRemarks()
    {
        var id = Guid.NewGuid();
        var existing = new AttendanceRecord
        {
            Id = id,
            SchoolId = SchoolId,
            StudentId = StudentId,
            Date = new DateOnly(2026, 7, 8),
            Status = AttendanceStatus.Absent,
            Remarks = null
        };
        _attendanceRepository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        var request = new UpdateAttendanceRequest(AttendanceStatus.Excused, "Doctor note provided");

        var result = await _sut.UpdateAttendanceAsync(id, request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(AttendanceStatus.Excused, result.Value.Status);
        Assert.Equal("Doctor note provided", result.Value.Remarks);
        _attendanceRepository.Verify(r => r.UpdateAsync(
            It.Is<AttendanceRecord>(a => a.Status == AttendanceStatus.Excused && a.Remarks == "Doctor note provided"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetStudentAttendanceHistoryAsync_WhenStudentDoesNotExist_ReturnsStudentNotFoundError()
    {
        _studentRepository.Setup(r => r.GetByIdAsync(StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Student?)null);

        var result = await _sut.GetStudentAttendanceHistoryAsync(
            StudentId, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task GetStudentAttendanceHistoryAsync_WhenStudentExists_ReturnsRecordsInRange()
    {
        _studentRepository.Setup(r => r.GetByIdAsync(StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ExistingStudent());

        var records = new List<AttendanceRecord>
        {
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = StudentId, Date = new DateOnly(2026, 7, 1), Status = AttendanceStatus.Present },
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = StudentId, Date = new DateOnly(2026, 7, 2), Status = AttendanceStatus.Absent }
        };
        _attendanceRepository.Setup(r => r.GetByStudentAndDateRangeAsync(
                StudentId, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);

        var result = await _sut.GetStudentAttendanceHistoryAsync(
            StudentId, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Count);
    }

    [Fact]
    public async Task GetDailySummaryAsync_CountsEachStatusCorrectly()
    {
        var date = new DateOnly(2026, 7, 8);
        var records = new List<AttendanceRecord>
        {
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = Guid.NewGuid(), Date = date, Status = AttendanceStatus.Present },
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = Guid.NewGuid(), Date = date, Status = AttendanceStatus.Present },
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = Guid.NewGuid(), Date = date, Status = AttendanceStatus.Absent },
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = Guid.NewGuid(), Date = date, Status = AttendanceStatus.Late },
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = Guid.NewGuid(), Date = date, Status = AttendanceStatus.Excused },
            new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = Guid.NewGuid(), Date = date, Status = AttendanceStatus.Excused }
        };
        _attendanceRepository.Setup(r => r.GetByDateAsync(date, It.IsAny<CancellationToken>())).ReturnsAsync(records);

        var result = await _sut.GetDailySummaryAsync(date, CancellationToken.None);

        Assert.Equal(2, result.TotalPresent);
        Assert.Equal(1, result.TotalAbsent);
        Assert.Equal(1, result.TotalLate);
        Assert.Equal(2, result.TotalExcused);
    }

    [Fact]
    public async Task GetDailySummaryAsync_WhenNoRecords_ReturnsAllZeroCounts()
    {
        var date = new DateOnly(2026, 7, 8);
        _attendanceRepository.Setup(r => r.GetByDateAsync(date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AttendanceRecord>());

        var result = await _sut.GetDailySummaryAsync(date, CancellationToken.None);

        Assert.Equal(0, result.TotalPresent);
        Assert.Equal(0, result.TotalAbsent);
        Assert.Equal(0, result.TotalLate);
        Assert.Equal(0, result.TotalExcused);
    }

    [Fact]
    public async Task NotifyAbsenteesAsync_WhenNoAbsentRecords_ReturnsZeroCountsAndCallsNoNotifications()
    {
        var date = new DateOnly(2026, 7, 8);
        _attendanceRepository.Setup(r => r.GetByDateAsync(date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AttendanceRecord>
            {
                new() { Id = Guid.NewGuid(), SchoolId = SchoolId, StudentId = Guid.NewGuid(), Date = date, Status = AttendanceStatus.Present }
            });

        var result = await _sut.NotifyAbsenteesAsync(date, CancellationToken.None);

        Assert.Equal(0, result.TotalAbsent);
        Assert.Empty(result.Results);
        _guardianNotificationService.Verify(
            n => n.NotifyAbsenceAsync(It.IsAny<GuardianNotificationRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task NotifyAbsenteesAsync_NotifiesEveryAbsentStudentAndAggregatesSuccessAndFailure()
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

        var result = await _sut.NotifyAbsenteesAsync(date, CancellationToken.None);

        Assert.Equal(2, result.TotalAbsent);
        Assert.Equal(1, result.NotifiedSuccessfully);
        Assert.Equal(1, result.Failed);
        Assert.Contains(result.Results, r => r.StudentId == studentA.Id && r.Success);
        Assert.Contains(result.Results, r => r.StudentId == studentB.Id && !r.Success);
    }
}

using Moq;
using ScholarTrack.Application.Attendance.Commands.UpdateAttendance;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Enums;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Tests.Attendance.Commands.UpdateAttendance;

public class UpdateAttendanceCommandHandlerTests
{
    private static readonly Guid SchoolId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();

    private readonly Mock<IAttendanceRepository> _attendanceRepository = new();
    private readonly UpdateAttendanceCommandHandler _sut;

    public UpdateAttendanceCommandHandlerTests()
    {
        _sut = new UpdateAttendanceCommandHandler(_attendanceRepository.Object);
    }

    [Fact]
    public async Task Handle_WhenRecordDoesNotExist_ReturnsRecordNotFoundError()
    {
        var id = Guid.NewGuid();
        _attendanceRepository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AttendanceRecord?)null);

        var request = new UpdateAttendanceRequest(AttendanceStatus.Excused, "Doctor note");

        var result = await _sut.Handle(new UpdateAttendanceCommand(id, request), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Handle_WhenRecordExists_UpdatesStatusAndRemarks()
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

        var result = await _sut.Handle(new UpdateAttendanceCommand(id, request), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(AttendanceStatus.Excused, result.Value.Status);
        Assert.Equal("Doctor note provided", result.Value.Remarks);
        _attendanceRepository.Verify(r => r.UpdateAsync(
            It.Is<AttendanceRecord>(a => a.Status == AttendanceStatus.Excused && a.Remarks == "Doctor note provided"),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}

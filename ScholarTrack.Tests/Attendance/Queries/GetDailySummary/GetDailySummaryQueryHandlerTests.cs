using Moq;
using ScholarTrack.Application.Attendance.Queries.GetDailySummary;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Enums;

namespace ScholarTrack.Tests.Attendance.Queries.GetDailySummary;

public class GetDailySummaryQueryHandlerTests
{
    private static readonly Guid SchoolId = Guid.NewGuid();

    private readonly Mock<IAttendanceRepository> _attendanceRepository = new();
    private readonly GetDailySummaryQueryHandler _sut;

    public GetDailySummaryQueryHandlerTests()
    {
        _sut = new GetDailySummaryQueryHandler(_attendanceRepository.Object);
    }

    [Fact]
    public async Task Handle_CountsEachStatusCorrectly()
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

        var result = await _sut.Handle(new GetDailySummaryQuery(date), CancellationToken.None);

        Assert.Equal(2, result.TotalPresent);
        Assert.Equal(1, result.TotalAbsent);
        Assert.Equal(1, result.TotalLate);
        Assert.Equal(2, result.TotalExcused);
    }

    [Fact]
    public async Task Handle_WhenNoRecords_ReturnsAllZeroCounts()
    {
        var date = new DateOnly(2026, 7, 8);
        _attendanceRepository.Setup(r => r.GetByDateAsync(date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AttendanceRecord>());

        var result = await _sut.Handle(new GetDailySummaryQuery(date), CancellationToken.None);

        Assert.Equal(0, result.TotalPresent);
        Assert.Equal(0, result.TotalAbsent);
        Assert.Equal(0, result.TotalLate);
        Assert.Equal(0, result.TotalExcused);
    }
}

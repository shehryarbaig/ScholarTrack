using Moq;
using ScholarTrack.Application.Attendance.Queries.GetStudentAttendanceHistory;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Enums;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Tests.Attendance.Queries.GetStudentAttendanceHistory;

public class GetStudentAttendanceHistoryQueryHandlerTests
{
    private static readonly Guid SchoolId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();

    private readonly Mock<IStudentRepository> _studentRepository = new();
    private readonly Mock<IAttendanceRepository> _attendanceRepository = new();
    private readonly GetStudentAttendanceHistoryQueryHandler _sut;

    public GetStudentAttendanceHistoryQueryHandlerTests()
    {
        _sut = new GetStudentAttendanceHistoryQueryHandler(_studentRepository.Object, _attendanceRepository.Object);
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
    public async Task Handle_WhenStudentDoesNotExist_ReturnsStudentNotFoundError()
    {
        _studentRepository.Setup(r => r.GetByIdAsync(StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Student?)null);

        var result = await _sut.Handle(
            new GetStudentAttendanceHistoryQuery(StudentId, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Handle_WhenStudentExists_ReturnsRecordsInRange()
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

        var result = await _sut.Handle(
            new GetStudentAttendanceHistoryQuery(StudentId, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Count);
    }
}

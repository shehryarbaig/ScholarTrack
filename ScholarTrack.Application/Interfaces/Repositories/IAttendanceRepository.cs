using ScholarTrack.Domain.Entities;

namespace ScholarTrack.Application.Interfaces.Repositories;

public interface IAttendanceRepository
{
    Task<AttendanceRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<AttendanceRecord?> GetByStudentAndDateAsync(Guid studentId, DateOnly date, CancellationToken cancellationToken);

    Task<IReadOnlyList<AttendanceRecord>> GetByStudentAndDateRangeAsync(
        Guid studentId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);

    Task<IReadOnlyList<AttendanceRecord>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken);

    Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken);

    Task UpdateAsync(AttendanceRecord record, CancellationToken cancellationToken);
}

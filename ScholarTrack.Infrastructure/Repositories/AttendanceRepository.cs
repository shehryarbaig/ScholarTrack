using Microsoft.EntityFrameworkCore;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Infrastructure.Data;

namespace ScholarTrack.Infrastructure.Repositories;

public class AttendanceRepository : IAttendanceRepository
{
    private readonly ScholarTrackDbContext _context;

    public AttendanceRepository(ScholarTrackDbContext context)
    {
        _context = context;
    }

    public Task<AttendanceRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _context.AttendanceRecords.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public Task<AttendanceRecord?> GetByStudentAndDateAsync(Guid studentId, DateOnly date, CancellationToken cancellationToken)
    {
        return _context.AttendanceRecords
            .FirstOrDefaultAsync(a => a.StudentId == studentId && a.Date == date, cancellationToken);
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetByStudentAndDateRangeAsync(
        Guid studentId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        return await _context.AttendanceRecords
            .AsNoTracking()
            .Where(a => a.StudentId == studentId && a.Date >= startDate && a.Date <= endDate)
            .OrderBy(a => a.Date)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken)
    {
        return await _context.AttendanceRecords
            .AsNoTracking()
            .Where(a => a.Date == date)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken)
    {
        await _context.AttendanceRecords.AddAsync(record, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(AttendanceRecord record, CancellationToken cancellationToken)
    {
        _context.AttendanceRecords.Update(record);
        await _context.SaveChangesAsync(cancellationToken);
    }
}

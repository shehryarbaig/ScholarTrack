using Microsoft.EntityFrameworkCore;
using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Infrastructure.Data;

namespace ScholarTrack.Infrastructure.Repositories;

public class StudentRepository : IStudentRepository
{
    private readonly ScholarTrackDbContext _context;

    public StudentRepository(ScholarTrackDbContext context)
    {
        _context = context;
    }

    public Task<Student?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _context.Students.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public Task<Student?> GetByRollNumberAsync(string rollNumber, CancellationToken cancellationToken)
    {
        return _context.Students.FirstOrDefaultAsync(s => s.RollNumber == rollNumber, cancellationToken);
    }

    public Task<bool> ExistsByRollNumberAsync(string rollNumber, CancellationToken cancellationToken)
    {
        return _context.Students.AnyAsync(s => s.RollNumber == rollNumber, cancellationToken);
    }

    public Task<PagedResponse<Student>> GetAllAsync(PagedRequest request, CancellationToken cancellationToken)
    {
        return _context.Students
            .AsNoTracking()
            .OrderBy(s => s.RollNumber)
            .ToPagedResponseAsync(request, cancellationToken);
    }

    public async Task<IReadOnlyList<Student>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        return await _context.Students
            .AsNoTracking()
            .Where(s => ids.Contains(s.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Student student, CancellationToken cancellationToken)
    {
        await _context.Students.AddAsync(student, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }
}

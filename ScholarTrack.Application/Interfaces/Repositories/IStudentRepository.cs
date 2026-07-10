using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Domain.Entities;

namespace ScholarTrack.Application.Interfaces.Repositories;

public interface IStudentRepository
{
    Task<Student?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Student?> GetByRollNumberAsync(string rollNumber, CancellationToken cancellationToken);

    Task<bool> ExistsByRollNumberAsync(string rollNumber, CancellationToken cancellationToken);

    Task<PagedResponse<Student>> GetAllAsync(PagedRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<Student>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task AddAsync(Student student, CancellationToken cancellationToken);
}

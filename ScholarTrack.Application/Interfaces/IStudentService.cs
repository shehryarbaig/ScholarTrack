using ScholarTrack.Application.DTOs.Students;

namespace ScholarTrack.Application.Interfaces;

public interface IStudentService
{
    Task<StudentResponse> RegisterStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<StudentResponse>> GetAllStudentsAsync(CancellationToken cancellationToken);
}

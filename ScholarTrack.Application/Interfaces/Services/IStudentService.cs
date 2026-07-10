using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Application.DTOs.Students;

namespace ScholarTrack.Application.Interfaces.Services;

public interface IStudentService
{
    Task<StudentResponse> RegisterStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken);

    Task<PagedResponse<StudentResponse>> GetAllStudentsAsync(PagedRequest request, CancellationToken cancellationToken);
}

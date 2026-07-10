using CSharpFunctionalExtensions;
using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Application.DTOs.Students;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Interfaces.Services;

public interface IStudentService
{
    Task<Result<StudentResponse, DomainError>> RegisterStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken);

    Task<PagedResponse<StudentResponse>> GetAllStudentsAsync(PagedRequest request, CancellationToken cancellationToken);
}

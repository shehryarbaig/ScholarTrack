using MediatR;
using ScholarTrack.Application.DTOs.Common;
using ScholarTrack.Application.DTOs.Students;

namespace ScholarTrack.Application.Students.Queries.GetAllStudents;

public sealed record GetAllStudentsQuery(PagedRequest Request) : IRequest<PagedResponse<StudentResponse>>;

using CSharpFunctionalExtensions;
using MediatR;
using ScholarTrack.Application.DTOs.Students;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Students.Commands.RegisterStudent;

public sealed record RegisterStudentCommand(CreateStudentRequest Request) : IRequest<Result<StudentResponse, DomainError>>;

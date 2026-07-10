using CSharpFunctionalExtensions;
using MediatR;
using ScholarTrack.Application.DTOs.Auth;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Application.Auth.Commands.Login;

public sealed record LoginCommand(LoginRequest Request) : IRequest<Result<LoginResponse, DomainError>>;

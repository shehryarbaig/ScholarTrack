using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Mvc;
using ScholarTrack.Domain.Errors;

namespace ScholarTrack.Api.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(
        this Result<T, DomainError> result, HttpContext httpContext, Func<T, IActionResult>? onSuccess = null)
    {
        if (result.IsSuccess)
        {
            return onSuccess is null ? new OkObjectResult(result.Value) : onSuccess(result.Value);
        }

        var statusCode = result.Error.Type switch
        {
            DomainErrorType.Conflict => StatusCodes.Status409Conflict,
            DomainErrorType.NotFound => StatusCodes.Status404NotFound,
            DomainErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = result.Error.Title,
            Detail = result.Error.Message,
            Instance = httpContext.Request.Path
        };

        return new ObjectResult(problemDetails) { StatusCode = statusCode };
    }
}

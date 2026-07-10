using Microsoft.AspNetCore.Authorization;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Exceptions;

namespace ScholarTrack.Api.Middleware;

public class TenantResolutionMiddleware
{
    private const string HeaderName = "X-School-Id";

    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantService tenantService)
    {
        var allowsAnonymous = context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null;

        if (!context.Request.Headers.TryGetValue(HeaderName, out var headerValue))
        {
            if (allowsAnonymous)
            {
                await _next(context);
                return;
            }

            throw InvalidTenantHeaderException.Missing();
        }

        if (!Guid.TryParse(headerValue, out var schoolId))
        {
            throw InvalidTenantHeaderException.Malformed(headerValue.ToString());
        }

        tenantService.SetSchoolId(schoolId);

        await _next(context);
    }
}

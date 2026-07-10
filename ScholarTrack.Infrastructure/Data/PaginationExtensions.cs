using Microsoft.EntityFrameworkCore;
using ScholarTrack.Application.DTOs.Common;

namespace ScholarTrack.Infrastructure.Data;

public static class PaginationExtensions
{
    private const int MaxPageSize = 100;

    public static async Task<PagedResponse<T>> ToPagedResponseAsync<T>(
        this IQueryable<T> source, PagedRequest request, CancellationToken cancellationToken)
    {
        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        var totalCount = await source.CountAsync(cancellationToken);
        var items = await source
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<T>(items, pageNumber, pageSize, totalCount);
    }
}

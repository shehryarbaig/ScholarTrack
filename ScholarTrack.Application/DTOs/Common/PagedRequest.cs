namespace ScholarTrack.Application.DTOs.Common;

public class PagedRequest
{
    public int PageNumber { get; init; } = 1;

    public int PageSize { get; init; } = 20;
}

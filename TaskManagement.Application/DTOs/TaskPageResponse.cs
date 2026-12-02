namespace TaskManagement.Application.DTOs;

public sealed record TaskPageResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

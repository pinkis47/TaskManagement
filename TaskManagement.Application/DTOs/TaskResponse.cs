using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.DTOs;

public sealed record TaskResponse(Guid Id, string Title, string? Description, TaskStatus Status, DateOnly DueDate, Guid UserId, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

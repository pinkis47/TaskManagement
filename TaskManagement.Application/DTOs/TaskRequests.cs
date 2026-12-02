using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.DTOs;

public sealed record CreateTaskRequest(string Title, string? Description, TaskStatus Status, DateTimeOffset DueDate);
public sealed record UpdateTaskRequest(string Title, string? Description, TaskStatus Status, DateTimeOffset DueDate);

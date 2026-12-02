using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.DTOs;

public sealed record CreateTaskRequest(string Title, string? Description, TaskStatus Status, DateOnly DueDate);
public sealed record UpdateTaskRequest(string Title, string? Description, TaskStatus Status, DateOnly DueDate);

using TaskManagement.Domain.Enums;

namespace TaskManagement.Domain.Entities;

public sealed class TaskItem
{
    private TaskItem() { }

    public TaskItem(string title, string? description, TaskStatus status, DateTimeOffset dueDate, Guid userId, DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        CreatedAt = now;
        Update(title, description, status, dueDate, now);
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public TaskStatus Status { get; private set; }
    public DateTimeOffset DueDate { get; private set; }
    public Guid UserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public void Update(string title, string? description, TaskStatus status, DateTimeOffset dueDate, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Title is required.", nameof(title));
        if (title.Trim().Length > 100) throw new ArgumentException("Title cannot exceed 100 characters.", nameof(title));
        if (description?.Length > 1000) throw new ArgumentException("Description cannot exceed 1000 characters.", nameof(description));
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status), "Status is invalid.");
        if (dueDate.UtcDateTime.Date < now.UtcDateTime.Date) throw new ArgumentException("Due date cannot be in the past.", nameof(dueDate));

        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Status = status;
        DueDate = dueDate;
        UpdatedAt = now;
    }
}

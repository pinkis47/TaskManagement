namespace TaskManagement.Domain.Entities;

public sealed class AppUser
{
    private AppUser() { }

    public AppUser(string email, string passwordHash, DateTimeOffset createdAt)
    {
        Id = Guid.NewGuid();
        Email = email.Trim();
        NormalizedEmail = Email.ToUpperInvariant();
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string NormalizedEmail { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public ICollection<TaskItem> Tasks { get; private set; } = new List<TaskItem>();
}

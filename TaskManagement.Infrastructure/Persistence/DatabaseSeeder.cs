using Microsoft.EntityFrameworkCore;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Security;

namespace TaskManagement.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(TaskManagementDbContext db, Pbkdf2PasswordService passwords, CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken)) return;

        var user = new AppUser("demo@taskapp.com", passwords.Hash("Demo123!"), DateTimeOffset.UtcNow);
        var now = DateTimeOffset.UtcNow;
        var examples = new[]
        {
            new TaskItem("Review project proposal", "Read the latest draft and leave feedback.", TaskStatus.Pending, now.AddDays(1), user.Id, now),
            new TaskItem("Prepare sprint plan", "Break down the next sprint backlog.", TaskStatus.InProgress, now.AddDays(2), user.Id, now),
            new TaskItem("Update dependencies", "Review and update approved packages.", TaskStatus.Pending, now.AddDays(3), user.Id, now),
            new TaskItem("Write release notes", "Summarize changes for the upcoming release.", TaskStatus.Completed, now.AddDays(4), user.Id, now),
            new TaskItem("Schedule team retrospective", "Find a time that works for the team.", TaskStatus.Pending, now.AddDays(5), user.Id, now)
        };
        await db.Users.AddAsync(user, cancellationToken);
        await db.Tasks.AddRangeAsync(examples, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}

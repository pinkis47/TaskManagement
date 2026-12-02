using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(TaskManagementDbContext db, IPasswordService passwords, CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken)) return;

        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var user = new AppUser("demo@taskapp.com", passwords.Hash("Demo123!"), now);
        var examples = new[]
        {
            new TaskItem("Review project proposal", "Read the latest draft and leave feedback.", TaskStatus.Pending, today.AddDays(1), user.Id, now),
            new TaskItem("Prepare sprint plan", "Break down the next sprint backlog.", TaskStatus.InProgress, today.AddDays(2), user.Id, now),
            new TaskItem("Update dependencies", "Review and update approved packages.", TaskStatus.Pending, today.AddDays(3), user.Id, now),
            new TaskItem("Write release notes", "Summarize changes for the upcoming release.", TaskStatus.Completed, today.AddDays(4), user.Id, now),
            new TaskItem("Schedule team retrospective", "Find a time that works for the team.", TaskStatus.Pending, today.AddDays(5), user.Id, now)
        };
        await db.Users.AddAsync(user, cancellationToken);
        await db.Tasks.AddRangeAsync(examples, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.Tests.Infrastructure;

public sealed class TaskRepositoryTests
{
    [Fact]
    public async Task Repository_supports_create_read_and_delete_scoped_to_user()
    {
        var options = new DbContextOptionsBuilder<TaskManagementDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new TaskManagementDbContext(options);
        var repository = new TaskRepository(db);
        var userId = Guid.NewGuid();
        var task = new TaskItem("Test task", "Details", TaskStatus.Pending, DateTimeOffset.UtcNow.AddDays(1), userId, DateTimeOffset.UtcNow);
        await repository.AddAsync(task, CancellationToken.None);
        await repository.SaveChangesAsync(CancellationToken.None);

        (await repository.GetForUserAsync(task.Id, userId, CancellationToken.None)).Should().NotBeNull();
        (await repository.GetForUserAsync(task.Id, Guid.NewGuid(), CancellationToken.None)).Should().BeNull();
        (await repository.GetAllForUserAsync(userId, CancellationToken.None)).Should().ContainSingle();

        repository.Remove(await repository.GetForUserAsync(task.Id, userId, CancellationToken.None) ?? throw new InvalidOperationException());
        await repository.SaveChangesAsync(CancellationToken.None);
        (await repository.GetForUserAsync(task.Id, userId, CancellationToken.None)).Should().BeNull();
    }
}

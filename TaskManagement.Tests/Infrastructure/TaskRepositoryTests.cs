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
        var task = new TaskItem("Test task", "Details", TaskStatus.Pending, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1), userId, DateTimeOffset.UtcNow);
        var otherUserTask = new TaskItem("Private task", null, TaskStatus.Pending, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1), Guid.NewGuid(), DateTimeOffset.UtcNow);
        await repository.AddAsync(task, CancellationToken.None);
        await repository.AddAsync(otherUserTask, CancellationToken.None);
        await repository.SaveChangesAsync(CancellationToken.None);

        (await repository.GetForUserAsync(task.Id, userId, CancellationToken.None)).Should().NotBeNull();
        (await repository.GetForUserAsync(task.Id, Guid.NewGuid(), CancellationToken.None)).Should().BeNull();
        var page = await repository.GetAllForUserAsync(userId, 1, 10, CancellationToken.None);
        page.Items.Should().ContainSingle().Which.Id.Should().Be(task.Id);
        page.TotalCount.Should().Be(1);

        repository.Remove(await repository.GetForUserAsync(task.Id, userId, CancellationToken.None) ?? throw new InvalidOperationException());
        await repository.SaveChangesAsync(CancellationToken.None);
        (await repository.GetForUserAsync(task.Id, userId, CancellationToken.None)).Should().BeNull();
    }
}

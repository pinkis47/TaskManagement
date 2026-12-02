using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Persistence;

public sealed class TaskRepository(TaskManagementDbContext db) : ITaskRepository
{
    public async Task<IReadOnlyList<TaskItem>> GetAllForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Tasks.AsNoTracking().Where(x => x.UserId == userId).OrderBy(x => x.DueDate).ToListAsync(cancellationToken);

    public Task<TaskItem?> GetForUserAsync(Guid taskId, Guid userId, CancellationToken cancellationToken) =>
        db.Tasks.SingleOrDefaultAsync(x => x.Id == taskId && x.UserId == userId, cancellationToken);

    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken) => await db.Tasks.AddAsync(task, cancellationToken);
    public void Remove(TaskItem task) => db.Tasks.Remove(task);
    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}

public sealed class UserRepository(TaskManagementDbContext db) : IUserRepository
{
    public Task<AppUser?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        db.Users.SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);

    public Task<AppUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task AddAsync(AppUser user, CancellationToken cancellationToken) => await db.Users.AddAsync(user, cancellationToken);
    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}

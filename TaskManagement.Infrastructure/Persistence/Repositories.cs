using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Infrastructure.Persistence;

public sealed class TaskRepository(TaskManagementDbContext db) : ITaskRepository
{
    public async Task<TaskPageResponse<TaskItem>> GetAllForUserAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (int)Math.Min((long)(page - 1) * pageSize, int.MaxValue);
        var query = db.Tasks.AsNoTracking().Where(x => x.UserId == userId);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(x => x.DueDate).ThenBy(x => x.Id)
            .Skip(offset).Take(pageSize).ToListAsync(cancellationToken);
        return new TaskPageResponse<TaskItem>(items, page, pageSize, totalCount);
    }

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

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 } sqlException
            && sqlException.Message.Contains("IX_Users_NormalizedEmail", StringComparison.Ordinal))
        {
            throw new ConflictException("An account with this email already exists.");
        }
    }
}

using AutoMapper;
using FluentValidation;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Application.Services;

public sealed class TaskService(ITaskRepository tasks, IMapper mapper, IValidator<CreateTaskRequest> createValidator, IValidator<UpdateTaskRequest> updateValidator) : ITaskService
{
    public async Task<IReadOnlyList<TaskResponse>> GetAllAsync(Guid userId, CancellationToken cancellationToken)
    {
        var records = await tasks.GetAllForUserAsync(userId, cancellationToken);
        return mapper.Map<IReadOnlyList<TaskResponse>>(records);
    }

    public async Task<TaskResponse> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var task = await FindTaskAsync(id, userId, cancellationToken);
        return mapper.Map<TaskResponse>(task);
    }

    public async Task<TaskResponse> CreateAsync(CreateTaskRequest request, Guid userId, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var task = new TaskItem(request.Title, request.Description, request.Status, request.DueDate, userId, DateTimeOffset.UtcNow);
        await tasks.AddAsync(task, cancellationToken);
        await tasks.SaveChangesAsync(cancellationToken);
        return mapper.Map<TaskResponse>(task);
    }

    public async Task<TaskResponse> UpdateAsync(Guid id, UpdateTaskRequest request, Guid userId, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var task = await FindTaskAsync(id, userId, cancellationToken);
        task.Update(request.Title, request.Description, request.Status, request.DueDate, DateTimeOffset.UtcNow);
        await tasks.SaveChangesAsync(cancellationToken);
        return mapper.Map<TaskResponse>(task);
    }

    public async Task DeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var task = await FindTaskAsync(id, userId, cancellationToken);
        tasks.Remove(task);
        await tasks.SaveChangesAsync(cancellationToken);
    }

    private async Task<TaskItem> FindTaskAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        await tasks.GetForUserAsync(id, userId, cancellationToken) ?? throw new NotFoundException("Task not found.");
}

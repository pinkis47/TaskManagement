using AutoMapper;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Mapping;
using TaskManagement.Application.Services;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Tests.Application;

public sealed class TaskServiceTests
{
    private readonly Mock<ITaskRepository> _repository = new();
    private readonly IMapper _mapper = new MapperConfiguration(config => config.AddProfile<TaskMappingProfile>(), NullLoggerFactory.Instance).CreateMapper();
    private readonly TaskService _service;

    public TaskServiceTests() => _service = new TaskService(_repository.Object, _mapper, new CreateTaskValidator(TimeProvider.System), new UpdateTaskValidator(TimeProvider.System), TimeProvider.System);

    [Fact]
    public async Task CreateAsync_persists_task_for_authenticated_user()
    {
        var userId = Guid.NewGuid();
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        _repository.Setup(x => x.AddAsync(It.IsAny<TaskItem>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _repository.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await _service.CreateAsync(new CreateTaskRequest("Task", null, TaskStatus.Pending, dueDate), userId, CancellationToken.None);

        result.Title.Should().Be("Task");
        result.UserId.Should().Be(userId);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_rejects_invalid_input()
    {
        var request = new CreateTaskRequest("", null, TaskStatus.Pending, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));
        var act = () => _service.CreateAsync(request, Guid.NewGuid(), CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>();
        _repository.Verify(x => x.AddAsync(It.IsAny<TaskItem>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_hides_tasks_owned_by_another_user()
    {
        _repository.Setup(x => x.GetForUserAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((TaskItem?)null);

        var act = () => _service.GetByIdAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_removes_only_the_users_task()
    {
        var userId = Guid.NewGuid();
        var task = new TaskItem("Owned", null, TaskStatus.Pending, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1), userId, DateTimeOffset.UtcNow);
        _repository.Setup(x => x.GetForUserAsync(task.Id, userId, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _repository.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        await _service.DeleteAsync(task.Id, userId, CancellationToken.None);

        _repository.Verify(x => x.Remove(task), Times.Once);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}

using FluentAssertions;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Tests.Application;

public sealed class TaskValidationTests
{
    private static readonly DateOnly Today = new(2026, 12, 2);
    private readonly CreateTaskValidator _validator = new(TimeProvider.System);

    [Fact]
    public async Task Valid_task_with_due_date_today_is_accepted()
    {
        var request = new CreateTaskRequest("Task", new string('x', 1000), TaskStatus.Completed, DateOnly.FromDateTime(DateTime.UtcNow));
        var result = await _validator.ValidateAsync(request);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Title_over_100_characters_is_rejected()
    {
        var request = new CreateTaskRequest(new string('x', 101), null, TaskStatus.Pending, Today.AddDays(1));
        var result = await _validator.ValidateAsync(request);
        result.Errors.Should().Contain(error => error.PropertyName == nameof(request.Title));
    }

    [Fact]
    public async Task Description_over_1000_characters_is_rejected()
    {
        var request = new CreateTaskRequest("Task", new string('x', 1001), TaskStatus.Pending, Today.AddDays(1));
        var result = await _validator.ValidateAsync(request);
        result.Errors.Should().Contain(error => error.PropertyName == nameof(request.Description));
    }

    [Fact]
    public async Task Invalid_enum_value_is_rejected()
    {
        var request = new CreateTaskRequest("Task", null, (TaskStatus)99, Today.AddDays(1));
        var result = await _validator.ValidateAsync(request);
        result.Errors.Should().Contain(error => error.PropertyName == nameof(request.Status));
    }
}

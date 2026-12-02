using FluentAssertions;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Tests.Domain;

public sealed class TaskItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly DueDate = new(2026, 12, 3);

    [Fact]
    public void Constructor_trims_title_and_initializes_timestamps()
    {
        var task = new TaskItem("  Plan release  ", "  Notes  ", TaskStatus.Pending, DueDate, Guid.NewGuid(), Now);

        task.Title.Should().Be("Plan release");
        task.Description.Should().Be("Notes");
        task.CreatedAt.Should().Be(Now);
        task.UpdatedAt.Should().Be(Now);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_rejects_blank_title(string title)
    {
        var act = () => new TaskItem(title, null, TaskStatus.Pending, DueDate, Guid.NewGuid(), Now);
        act.Should().Throw<ArgumentException>().WithMessage("Title is required.*");
    }

    [Fact]
    public void Update_rejects_title_over_100_characters() =>
        CreateValidTask().Invoking(task => task.Update(new string('x', 101), null, TaskStatus.Pending, DueDate, Now)).Should().Throw<ArgumentException>();

    [Fact]
    public void Update_rejects_description_over_1000_characters() =>
        CreateValidTask().Invoking(task => task.Update("Valid", new string('x', 1001), TaskStatus.Pending, DueDate, Now)).Should().Throw<ArgumentException>();

    [Fact]
    public void Update_rejects_invalid_status() =>
        CreateValidTask().Invoking(task => task.Update("Valid", null, (TaskStatus)99, DueDate, Now)).Should().Throw<ArgumentOutOfRangeException>();

    [Fact]
    public void Update_rejects_due_date_before_today() =>
        CreateValidTask().Invoking(task => task.Update("Valid", null, TaskStatus.Pending, DueDate.AddDays(-2), Now)).Should().Throw<ArgumentException>();

    private static TaskItem CreateValidTask() => new("Valid", null, TaskStatus.Pending, DueDate, Guid.NewGuid(), Now);
}

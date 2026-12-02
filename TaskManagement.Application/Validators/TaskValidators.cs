using FluentValidation;
using TaskManagement.Application.DTOs;

namespace TaskManagement.Application.Validators;

public sealed class CreateTaskValidator : AbstractValidator<CreateTaskRequest>
{
    public CreateTaskValidator(TimeProvider clock)
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.DueDate).Must(date => date >= DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime)).WithMessage("Due date cannot be in the past.");
        RuleFor(x => x.Status).IsInEnum();
    }
}

public sealed class UpdateTaskValidator : AbstractValidator<UpdateTaskRequest>
{
    public UpdateTaskValidator(TimeProvider clock)
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.DueDate).Must(date => date >= DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime)).WithMessage("Due date cannot be in the past.");
        RuleFor(x => x.Status).IsInEnum();
    }
}

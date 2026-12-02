using FluentValidation;
using TaskManagement.Application.DTOs;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Validators;

public sealed class CreateTaskValidator : AbstractValidator<CreateTaskRequest>
{
    public CreateTaskValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.DueDate).Must(date => date.UtcDateTime.Date >= DateTime.UtcNow.Date).WithMessage("Due date cannot be in the past.");
        RuleFor(x => x.Status).IsInEnum();
    }
}

public sealed class UpdateTaskValidator : AbstractValidator<UpdateTaskRequest>
{
    public UpdateTaskValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.DueDate).Must(date => date.UtcDateTime.Date >= DateTime.UtcNow.Date).WithMessage("Due date cannot be in the past.");
        RuleFor(x => x.Status).IsInEnum();
    }
}

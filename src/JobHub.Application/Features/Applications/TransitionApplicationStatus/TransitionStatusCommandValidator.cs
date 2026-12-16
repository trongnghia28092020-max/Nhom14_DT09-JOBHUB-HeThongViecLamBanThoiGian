using FluentValidation;
using JobHub.Domain.Applications;

namespace JobHub.Application.Features.Applications.TransitionApplicationStatus;

public sealed class TransitionStatusCommandValidator : AbstractValidator<TransitionStatusCommand>
{
    private static readonly ApplicationStatus[] EmployerTargets =
    [
        ApplicationStatus.Screening,
        ApplicationStatus.Rejected,
        ApplicationStatus.Hired
    ];

    public TransitionStatusCommandValidator()
    {
        RuleFor(command => command.ApplicationId).NotEmpty();
        RuleFor(command => command.TargetStatus)
            .Must(EmployerTargets.Contains)
            .WithMessage("Only SCREENING, REJECTED, or HIRED can be requested through this endpoint.");
        RuleFor(command => command.Note)
            .NotEmpty()
            .When(command => command.TargetStatus == ApplicationStatus.Rejected)
            .WithMessage("A rejection note is required.");
        RuleFor(command => command.Note).MaximumLength(2000);
    }
}

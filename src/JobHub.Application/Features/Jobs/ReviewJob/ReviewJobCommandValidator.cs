using FluentValidation;

namespace JobHub.Application.Features.Jobs.ReviewJob;

public sealed class ReviewJobCommandValidator : AbstractValidator<ReviewJobCommand>
{
    public ReviewJobCommandValidator()
    {
        RuleFor(command => command.JobId).NotEmpty();
        RuleFor(command => command.Action).IsInEnum();
        RuleFor(command => command.RejectReason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason) && reason.Trim().Length >= 15)
            .When(command => command.Action == ReviewAction.Reject)
            .WithMessage("BR-01: Reject reason must contain at least 15 characters.");
    }
}

using FluentValidation;

namespace JobHub.Application.Features.Applications.SubmitApplication;

public sealed class SubmitApplicationCommandValidator : AbstractValidator<SubmitApplicationCommand>
{
    public SubmitApplicationCommandValidator()
    {
        RuleFor(command => command.JobId).NotEmpty();
        RuleFor(command => command.CvUrl).NotEmpty().MaximumLength(2048);
        RuleFor(command => command.AvailableShifts).NotNull().NotEmpty();
        RuleForEach(command => command.AvailableShifts).NotEmpty().MaximumLength(100);
        RuleFor(command => command.IntroductionMessage).MaximumLength(2000);
    }
}

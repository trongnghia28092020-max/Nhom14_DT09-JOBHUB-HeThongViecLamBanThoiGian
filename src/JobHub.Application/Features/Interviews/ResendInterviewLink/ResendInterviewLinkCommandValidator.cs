using FluentValidation;

namespace JobHub.Application.Features.Interviews.ResendInterviewLink;

public sealed class ResendInterviewLinkCommandValidator : AbstractValidator<ResendInterviewLinkCommand>
{
    public ResendInterviewLinkCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(command => command.ApplicationId).NotEmpty();
        RuleFor(command => command.StartTime)
            .Must(startTime => startTime >= timeProvider.GetUtcNow().AddHours(6))
            .WithMessage("BR-03: Interview must start at least 6 hours from now.");
        RuleFor(command => command.DurationMins)
            .Must(duration => duration is 15 or 30 or 45 or 60)
            .WithMessage("Interview duration must be 15, 30, 45, or 60 minutes.");
        RuleFor(command => command.Mode)
            .Must(mode => mode is "ONLINE" or "OFFLINE")
            .WithMessage("Interview mode must be ONLINE or OFFLINE.");
        RuleFor(command => command.LocationOrLink).NotEmpty().MaximumLength(500);
        RuleFor(command => command.InterviewerContact).MaximumLength(200);
    }
}

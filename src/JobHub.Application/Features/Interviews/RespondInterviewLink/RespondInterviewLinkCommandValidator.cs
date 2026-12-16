using FluentValidation;

namespace JobHub.Application.Features.Interviews.RespondInterviewLink;

public sealed class RespondInterviewLinkCommandValidator
    : AbstractValidator<RespondInterviewLinkCommand>
{
    public RespondInterviewLinkCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(command => command.Token)
            .NotEmpty()
            .Must(token => token is { Length: 64 } && token.All(char.IsAsciiHexDigit))
            .WithMessage("Interview token must be 64 hexadecimal characters.");
        RuleFor(command => command.Decision)
            .Must(decision => decision is "CONFIRM" or "DECLINE" or "RESCHEDULE")
            .WithMessage("Decision must be CONFIRM, DECLINE, or RESCHEDULE.");
        RuleFor(command => command.Reason)
            .NotEmpty()
            .When(command => command.Decision == "DECLINE")
            .WithMessage("A reason is required to decline an interview.");
        RuleFor(command => command.Reason).MaximumLength(2000);
        RuleFor(command => command.ProposedSlots)
            .NotNull()
            .Must(slots => slots is { Count: >= 1 and <= 2 })
            .When(command => command.Decision == "RESCHEDULE")
            .WithMessage("BR-05: Propose between one and two alternative interview times.");
        RuleForEach(command => command.ProposedSlots!)
            .Must(slot => slot > timeProvider.GetUtcNow())
            .When(command => command.Decision == "RESCHEDULE" && command.ProposedSlots is not null)
            .WithMessage("Proposed interview times must be in the future.");
    }
}

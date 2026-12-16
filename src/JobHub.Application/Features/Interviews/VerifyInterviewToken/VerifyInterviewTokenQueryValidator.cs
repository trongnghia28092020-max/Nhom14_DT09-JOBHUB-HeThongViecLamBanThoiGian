using FluentValidation;
using JobHub.Domain.ValueObjects;

namespace JobHub.Application.Features.Interviews.VerifyInterviewToken;

public sealed class VerifyInterviewTokenQueryValidator : AbstractValidator<VerifyInterviewTokenQuery>
{
    public VerifyInterviewTokenQueryValidator()
    {
        RuleFor(query => query.Token)
            .NotEmpty()
            .Must(IsTokenFormatValid)
            .WithMessage("Interview token must be 64 hexadecimal characters.");
    }

    private static bool IsTokenFormatValid(string? token) =>
        token is { Length: 64 } && token.All(char.IsAsciiHexDigit);
}

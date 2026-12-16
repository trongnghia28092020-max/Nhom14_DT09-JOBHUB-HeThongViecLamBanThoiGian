using FluentValidation;

namespace JobHub.Application.Features.Auth.Register;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(command => command.Password)
            .NotEmpty()
            .MinimumLength(10)
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain a non-alphanumeric character.");
        RuleFor(command => command.FullName).NotEmpty().MaximumLength(200);
        RuleFor(command => command.PhoneNumber).NotEmpty().MaximumLength(30);
        RuleFor(command => command.AccountType).IsInEnum();
        RuleFor(command => command.CompanyName)
            .NotEmpty()
            .MaximumLength(200)
            .When(command => command.AccountType == AccountType.Employer);
        RuleFor(command => command.TaxCode)
            .NotEmpty()
            .MaximumLength(50)
            .When(command => command.AccountType == AccountType.Employer);
    }
}

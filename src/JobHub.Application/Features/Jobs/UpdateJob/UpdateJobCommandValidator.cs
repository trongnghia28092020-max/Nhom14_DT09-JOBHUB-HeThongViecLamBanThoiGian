using FluentValidation;

namespace JobHub.Application.Features.Jobs.UpdateJob;

public sealed class UpdateJobCommandValidator : AbstractValidator<UpdateJobCommand>
{
    public UpdateJobCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(command => command.JobId).NotEmpty();
        RuleFor(command => command.Title).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Description).NotEmpty();
        RuleFor(command => command.ShiftType).NotEmpty().MaximumLength(100);
        RuleFor(command => command.SalaryMin).GreaterThanOrEqualTo(0);
        RuleFor(command => command.SalaryMax)
            .GreaterThanOrEqualTo(command => command.SalaryMin)
            .WithMessage("SalaryMax must be greater than or equal to SalaryMin.");
        RuleFor(command => command.WorkLocation).NotEmpty().MaximumLength(500);
        RuleFor(command => command.Headcount).GreaterThanOrEqualTo(1);
        RuleFor(command => command.ExpireDate)
            .Must(expireDate => expireDate > timeProvider.GetUtcNow())
            .WithMessage("ExpireDate must be in the future.");
    }
}

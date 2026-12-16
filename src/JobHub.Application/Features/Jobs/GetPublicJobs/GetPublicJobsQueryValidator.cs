using FluentValidation;

namespace JobHub.Application.Features.Jobs.GetPublicJobs;

public sealed class GetPublicJobsQueryValidator : AbstractValidator<GetPublicJobsQuery>
{
    public GetPublicJobsQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        RuleFor(query => query.Shift).MaximumLength(100);
        RuleFor(query => query.District).MaximumLength(200);
        RuleFor(query => query.Search).MaximumLength(200);
        RuleFor(query => query.MinSalary).GreaterThanOrEqualTo(0).When(query => query.MinSalary.HasValue);
        RuleFor(query => query.MaxSalary).GreaterThanOrEqualTo(0).When(query => query.MaxSalary.HasValue);
        RuleFor(query => query.MaxSalary)
            .GreaterThanOrEqualTo(query => query.MinSalary)
            .When(query => query.MinSalary.HasValue && query.MaxSalary.HasValue);
    }
}

using FluentValidation;

namespace JobHub.Application.Features.Jobs.GetEmployerJobs;

public sealed class GetEmployerJobsQueryValidator : AbstractValidator<GetEmployerJobsQuery>
{
    public GetEmployerJobsQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

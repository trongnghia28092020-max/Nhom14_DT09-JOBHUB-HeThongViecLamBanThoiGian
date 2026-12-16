using FluentValidation;

namespace JobHub.Application.Features.Applications.GetJobApplications;

public sealed class GetJobApplicationsQueryValidator : AbstractValidator<GetJobApplicationsQuery>
{
    public GetJobApplicationsQueryValidator()
    {
        RuleFor(query => query.JobId).NotEmpty();
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

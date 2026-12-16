using FluentValidation;

namespace JobHub.Application.Features.Applications.GetStudentApplications;

public sealed class GetStudentApplicationsQueryValidator
    : AbstractValidator<GetStudentApplicationsQuery>
{
    public GetStudentApplicationsQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

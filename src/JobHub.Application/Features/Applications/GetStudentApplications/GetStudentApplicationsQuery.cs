using JobHub.Application.Common.Interfaces;
using JobHub.Application.Common.Models;
using JobHub.Application.Features.Applications.Models;

namespace JobHub.Application.Features.Applications.GetStudentApplications;

public sealed record GetStudentApplicationsQuery(int Page = 1, int PageSize = 20)
    : IQuery<PagedResponse<StudentApplicationDto>>;

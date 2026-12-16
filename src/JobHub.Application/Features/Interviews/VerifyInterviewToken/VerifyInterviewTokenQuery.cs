using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Interviews.Models;

namespace JobHub.Application.Features.Interviews.VerifyInterviewToken;

public sealed record VerifyInterviewTokenQuery(string Token)
    : IQuery<VerifyInterviewTokenResponse>
{
    public override string ToString() => "VerifyInterviewTokenQuery { Token = [REDACTED] }";
}

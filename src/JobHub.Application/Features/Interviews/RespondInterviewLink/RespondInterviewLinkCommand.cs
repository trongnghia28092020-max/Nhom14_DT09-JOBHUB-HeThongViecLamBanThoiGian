using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Interviews.Models;

namespace JobHub.Application.Features.Interviews.RespondInterviewLink;

public sealed record RespondInterviewLinkCommand(
    string Token,
    string Decision,
    string? Reason,
    IReadOnlyCollection<DateTimeOffset>? ProposedSlots)
    : ICommand<RespondInterviewResponse>
{
    public override string ToString() =>
        $"RespondInterviewLinkCommand {{ Token = [REDACTED], Decision = {Decision}, ProposedSlots = {ProposedSlots?.Count ?? 0} }}";
}

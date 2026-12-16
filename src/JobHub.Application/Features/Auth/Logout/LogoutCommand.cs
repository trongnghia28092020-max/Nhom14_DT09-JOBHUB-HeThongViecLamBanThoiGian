using JobHub.Application.Common.Interfaces;
using MediatR;

namespace JobHub.Application.Features.Auth.Logout;

public sealed record LogoutCommand(string RefreshToken) : ICommand<Unit>
{
    public override string ToString() => "LogoutCommand { RefreshToken = [REDACTED] }";
}

using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Auth.Models;

namespace JobHub.Application.Features.Auth.RefreshToken;

public sealed record RefreshTokenCommand(string RefreshToken)
    : ICommand<AuthenticationResponse>
{
    public override string ToString() => "RefreshTokenCommand { RefreshToken = [REDACTED] }";
}

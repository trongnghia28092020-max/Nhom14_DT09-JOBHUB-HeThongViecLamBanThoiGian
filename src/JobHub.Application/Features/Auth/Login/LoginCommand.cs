using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Auth.Models;

namespace JobHub.Application.Features.Auth.Login;

public sealed record LoginCommand(string Email, string Password)
    : ICommand<AuthenticationResponse>
{
    public override string ToString() => $"LoginCommand {{ Email = {Email}, Password = [REDACTED] }}";
}

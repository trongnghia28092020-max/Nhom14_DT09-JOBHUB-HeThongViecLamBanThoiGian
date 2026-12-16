namespace JobHub.Application.Features.Auth.Models;

public sealed record RegisterResponse(Guid UserId, string Email, string Role);

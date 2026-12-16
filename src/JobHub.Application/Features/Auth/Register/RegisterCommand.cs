using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Auth.Models;

namespace JobHub.Application.Features.Auth.Register;

public sealed record RegisterCommand(
    string Email,
    string Password,
    string FullName,
    string PhoneNumber,
    AccountType AccountType,
    string? CompanyName,
    string? TaxCode) : ICommand<RegisterResponse>
{
    public override string ToString() =>
        $"RegisterCommand {{ Email = {Email}, Password = [REDACTED], AccountType = {AccountType} }}";
}

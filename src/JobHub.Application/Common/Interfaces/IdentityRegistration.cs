namespace JobHub.Application.Common.Interfaces;

public sealed record IdentityRegistration(
    string Email,
    string Password,
    string FullName,
    string PhoneNumber,
    string Role,
    string? CompanyName,
    string? TaxCode)
{
    public override string ToString() =>
        $"IdentityRegistration {{ Email = {Email}, Password = [REDACTED], Role = {Role} }}";
}

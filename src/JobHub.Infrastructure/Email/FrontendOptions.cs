namespace JobHub.Infrastructure.Email;

public sealed class FrontendOptions
{
    public const string SectionName = "Frontend";

    public string InterviewConfirmationUrl { get; set; } = string.Empty;
}

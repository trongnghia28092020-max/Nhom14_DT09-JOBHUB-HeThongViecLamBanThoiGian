using JobHub.Domain.Common;

namespace JobHub.Domain.Applications;

public sealed class ApplicationStatusLog : BaseEntity
{
    private ApplicationStatusLog()
    {
    }

    internal ApplicationStatusLog(
        Guid applicationId,
        ApplicationStatus? fromStatus,
        ApplicationStatus toStatus,
        Guid changedBy,
        string? note,
        DateTimeOffset createdAt)
        : base(createdAt)
    {
        ApplicationId = applicationId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedBy = changedBy;
        Note = note;
    }

    public Guid ApplicationId { get; private set; }

    public ApplicationStatus? FromStatus { get; private set; }

    public ApplicationStatus ToStatus { get; private set; }

    public Guid ChangedBy { get; private set; }

    public string? Note { get; private set; }
}

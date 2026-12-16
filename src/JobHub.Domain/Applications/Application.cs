using JobHub.Domain.Common;
using JobHub.Domain.Applications.Events;
using JobHub.Domain.Jobs;

namespace JobHub.Domain.Applications;

public sealed class Application : BaseEntity
{
    private static readonly IReadOnlyDictionary<ApplicationStatus, ApplicationStatus[]> AllowedTransitions =
        new Dictionary<ApplicationStatus, ApplicationStatus[]>
        {
            [ApplicationStatus.Applied] = [ApplicationStatus.Screening],
            [ApplicationStatus.Screening] = [ApplicationStatus.InterviewInvited, ApplicationStatus.Rejected],
            [ApplicationStatus.InterviewInvited] = [ApplicationStatus.InterviewConfirmed, ApplicationStatus.Rejected],
            [ApplicationStatus.InterviewConfirmed] = [ApplicationStatus.Hired, ApplicationStatus.Rejected],
            [ApplicationStatus.Hired] = [],
            [ApplicationStatus.Rejected] = []
        };

    private readonly List<ApplicationStatusLog> _logs = [];
    private readonly List<string> _availableShifts = [];

    private Application()
    {
    }

    private Application(
        Guid jobId,
        Guid studentId,
        string cvUrl,
        IEnumerable<string> availableShifts,
        string? introductionMessage,
        DateTimeOffset submittedAt)
        : base(submittedAt)
    {
        if (jobId == Guid.Empty || studentId == Guid.Empty)
        {
            throw new DomainException("JobId và StudentId không được để trống.");
        }

        JobId = jobId;
        StudentId = studentId;
        CvUrl = Required(cvUrl, nameof(cvUrl));
        IntroductionMessage = string.IsNullOrWhiteSpace(introductionMessage)
            ? null
            : introductionMessage.Trim();
        _availableShifts.AddRange(NormalizeShifts(availableShifts));
        CurrentStatus = ApplicationStatus.Applied;
        _logs.Add(new ApplicationStatusLog(
            Id,
            null,
            CurrentStatus,
            studentId,
            "Application submitted",
            submittedAt));
    }

    public static Application Submit(
        JobPosting job,
        Guid studentId,
        string cvUrl,
        IEnumerable<string> availableShifts,
        string? introductionMessage,
        IEnumerable<Application> previousApplications,
        DateTimeOffset submittedAt)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(previousApplications);

        if (!job.CanAcceptApplicationsAt(submittedAt))
        {
            throw new DomainException("BR-01/BR-06: Tin không nhận hồ sơ tại thời điểm này.");
        }

        if (previousApplications.Any(application =>
                application.JobId == job.Id && application.StudentId == studentId))
        {
            throw new DomainException("BR-04: Sinh viên không thể nộp lại hồ sơ cho tin này.");
        }

        return new Application(
            job.Id,
            studentId,
            cvUrl,
            availableShifts,
            introductionMessage,
            submittedAt);
    }

    public Guid JobId { get; private set; }

    public Guid StudentId { get; private set; }

    public string CvUrl { get; private set; } = string.Empty;

    public IReadOnlyCollection<string> AvailableShifts => _availableShifts.AsReadOnly();

    public string? IntroductionMessage { get; private set; }

    public ApplicationStatus CurrentStatus { get; private set; }

    public string? RejectReason { get; private set; }

    public DateTimeOffset? ReviewedAt { get; private set; }

    public IReadOnlyCollection<ApplicationStatusLog> Logs => _logs.AsReadOnly();

    public bool CanTransitionTo(ApplicationStatus targetStatus) =>
        AllowedTransitions.TryGetValue(CurrentStatus, out var validNext)
        && validNext.Contains(targetStatus);

    public void TransitionTo(
        ApplicationStatus targetStatus,
        Guid actorId,
        string? note,
        DateTimeOffset now)
    {
        if (actorId == Guid.Empty)
        {
            throw new DomainException("ActorId không được để trống.");
        }

        if (!CanTransitionTo(targetStatus))
        {
            throw new DomainException(
                $"BR-02: Không thể chuyển trạng thái từ {CurrentStatus} sang {targetStatus}.");
        }

        var occurredAt = now.ToUniversalTime();
        var previousStatus = CurrentStatus;
        var normalizedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

        CurrentStatus = targetStatus;
        if (targetStatus == ApplicationStatus.Rejected)
        {
            RejectReason = normalizedNote;
        }

        if (previousStatus == ApplicationStatus.Applied && targetStatus == ApplicationStatus.Screening)
        {
            ReviewedAt = occurredAt;
        }

        _logs.Add(new ApplicationStatusLog(
            Id,
            previousStatus,
            targetStatus,
            actorId,
            normalizedNote,
            occurredAt));
        MarkUpdated(occurredAt);
        AddDomainEvent(new ApplicationStatusChangedEvent(
            Id,
            previousStatus,
            targetStatus,
            actorId,
            normalizedNote,
            occurredAt));
    }

    private static IEnumerable<string> NormalizeShifts(IEnumerable<string> availableShifts)
    {
        ArgumentNullException.ThrowIfNull(availableShifts);

        var shifts = availableShifts
            .Where(shift => !string.IsNullOrWhiteSpace(shift))
            .Select(shift => shift.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (shifts.Length == 0)
        {
            throw new DomainException("Phải chọn ít nhất một ca có thể làm việc.");
        }

        return shifts;
    }

    private static string Required(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{name} không được để trống.");
        }

        return value.Trim();
    }
}

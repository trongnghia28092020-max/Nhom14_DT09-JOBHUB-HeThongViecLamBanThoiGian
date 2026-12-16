using JobHub.Domain.Common;
using JobHub.Domain.Interviews.Events;
using JobHub.Domain.ValueObjects;
using JobHub.Domain.Applications;

namespace JobHub.Domain.Interviews;

public sealed class InterviewSchedule : BaseEntity
{
    public const int MinimumLeadTimeHours = 6;
    public const int MaximumLocationOrLinkLength = 500;
    public const int MaximumRescheduleRequests = 1;
    public const int MaximumProposedSlots = 2;

    private readonly List<DateTimeOffset> _proposedSlots = [];

    private InterviewSchedule()
    {
    }

    private InterviewSchedule(
        Guid applicationId,
        DateTimeOffset startTime,
        int durationMins,
        InterviewMode mode,
        string locationOrLink,
        string? interviewerContact,
        ExpiringToken token,
        DateTimeOffset createdAt,
        int rescheduleCount)
        : base(createdAt)
    {
        ApplicationId = applicationId;
        StartTime = startTime.ToUniversalTime();
        DurationMins = durationMins;
        Mode = mode;
        LocationOrLink = locationOrLink;
        InterviewerContact = interviewerContact;
        ConfirmTokenHash = token.Hash;
        ExpiresAt = token.ExpiresAt;
        TokenStatus = TokenStatus.Active;
        RescheduleCount = rescheduleCount;
    }

    public Guid ApplicationId { get; private set; }

    public DateTimeOffset StartTime { get; private set; }

    public int DurationMins { get; private set; }

    public InterviewMode Mode { get; private set; }

    public string LocationOrLink { get; private set; } = string.Empty;

    public string? InterviewerContact { get; private set; }

    public string ConfirmTokenHash { get; private set; } = string.Empty;

    public TokenStatus TokenStatus { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RespondedAt { get; private set; }

    public int RescheduleCount { get; private set; }

    public IReadOnlyCollection<DateTimeOffset> ProposedSlots => _proposedSlots.AsReadOnly();

    public static InterviewSchedule Schedule(
        Application application,
        DateTimeOffset startTime,
        int durationMins,
        InterviewMode mode,
        string locationOrLink,
        string? interviewerContact,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(application);
        if (application.CurrentStatus != ApplicationStatus.Screening)
        {
            throw new DomainException("BR-02/BR-03: Chỉ có thể mời phỏng vấn hồ sơ đang ở trạng thái SCREENING.");
        }

        var applicationId = application.Id;
        ValidateSchedule(applicationId, startTime, durationMins, mode, locationOrLink, createdAt);
        var token = ExpiringToken.Generate(createdAt, startTime);
        var schedule = new InterviewSchedule(
            applicationId,
            startTime,
            durationMins,
            mode,
            locationOrLink.Trim(),
            NormalizeOptional(interviewerContact),
            token,
            createdAt,
            rescheduleCount: 0);

        schedule.AddScheduledEvent(token, createdAt);
        return schedule;
    }

    public InterviewSchedule ScheduleAfterReschedule(
        Application application,
        DateTimeOffset startTime,
        int durationMins,
        InterviewMode mode,
        string locationOrLink,
        string? interviewerContact,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(application);
        if (TokenStatus != TokenStatus.RescheduleRequested
            || RescheduleCount != MaximumRescheduleRequests)
        {
            throw new DomainException("BR-05: Lịch mới chỉ được tạo sau đề xuất đổi lịch hợp lệ.");
        }

        if (application.Id != ApplicationId
            || application.CurrentStatus != ApplicationStatus.InterviewInvited)
        {
            throw new DomainException("BR-02/BR-05: Lịch mới phải thuộc cùng hồ sơ đang được mời phỏng vấn.");
        }

        ValidateSchedule(application.Id, startTime, durationMins, mode, locationOrLink, createdAt);
        var token = ExpiringToken.Generate(createdAt, startTime);
        var schedule = new InterviewSchedule(
            application.Id,
            startTime,
            durationMins,
            mode,
            locationOrLink.Trim(),
            NormalizeOptional(interviewerContact),
            token,
            createdAt,
            RescheduleCount);

        schedule.AddScheduledEvent(token, createdAt);
        return schedule;
    }

    public InterviewSchedule ResendAfterExpiry(
        Application application,
        DateTimeOffset startTime,
        int durationMins,
        InterviewMode mode,
        string locationOrLink,
        string? interviewerContact,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(application);
        if (TokenStatus != TokenStatus.Expired)
        {
            throw new DomainException("BR-03: Chỉ có thể cấp lại liên kết đã hết hạn.");
        }

        if (application.Id != ApplicationId
            || application.CurrentStatus != ApplicationStatus.InterviewInvited)
        {
            throw new DomainException("BR-03: Chỉ cấp lại lịch cho hồ sơ vẫn đang được mời phỏng vấn.");
        }

        ValidateSchedule(application.Id, startTime, durationMins, mode, locationOrLink, createdAt);
        var token = ExpiringToken.Generate(createdAt, startTime);
        var schedule = new InterviewSchedule(
            application.Id,
            startTime,
            durationMins,
            mode,
            locationOrLink.Trim(),
            NormalizeOptional(interviewerContact),
            token,
            createdAt,
            RescheduleCount);

        schedule.AddScheduledEvent(token, createdAt);
        return schedule;
    }

    public void Confirm(DateTimeOffset now)
    {
        EnsureActiveAndUnexpired(now);
        TokenStatus = TokenStatus.Used;
        RespondedAt = now.ToUniversalTime();
        MarkUpdated(now);
        AddResponseEvent(InterviewDecision.Confirm, now);
    }

    public void Decline(DateTimeOffset now)
    {
        EnsureActiveAndUnexpired(now);
        TokenStatus = TokenStatus.Used;
        RespondedAt = now.ToUniversalTime();
        MarkUpdated(now);
        AddResponseEvent(InterviewDecision.Decline, now);
    }

    public void RequestReschedule(IEnumerable<DateTimeOffset> proposedSlots, DateTimeOffset now)
    {
        EnsureActiveAndUnexpired(now);
        ArgumentNullException.ThrowIfNull(proposedSlots);

        if (RescheduleCount >= MaximumRescheduleRequests)
        {
            throw new DomainException("BR-05: Chỉ được đề xuất đổi lịch tối đa 1 lần.");
        }

        var nowUtc = now.ToUniversalTime();
        var slots = proposedSlots.Select(slot => slot.ToUniversalTime()).ToArray();
        if (slots.Length is < 1 or > MaximumProposedSlots || slots.Any(slot => slot <= nowUtc))
        {
            throw new DomainException("BR-05: Cần đề xuất từ 1 đến 2 khung giờ trong tương lai.");
        }

        _proposedSlots.Clear();
        _proposedSlots.AddRange(slots);
        RescheduleCount++;
        TokenStatus = TokenStatus.RescheduleRequested;
        RespondedAt = nowUtc;
        MarkUpdated(nowUtc);
        AddResponseEvent(InterviewDecision.Reschedule, nowUtc);
    }

    public void MarkExpired(DateTimeOffset now)
    {
        if (TokenStatus != TokenStatus.Active)
        {
            throw new DomainException("BR-03: Chỉ liên kết đang hoạt động mới có thể hết hạn.");
        }

        var nowUtc = now.ToUniversalTime();
        if (nowUtc < ExpiresAt)
        {
            throw new DomainException("BR-03: Không thể hết hạn liên kết trước expires_at.");
        }

        TokenStatus = TokenStatus.Expired;
        RespondedAt = nowUtc;
        MarkUpdated(nowUtc);
        AddDomainEvent(new InterviewTokenExpiredDomainEvent(Id, ApplicationId, nowUtc));
    }

    private static void ValidateSchedule(
        Guid applicationId,
        DateTimeOffset startTime,
        int durationMins,
        InterviewMode mode,
        string locationOrLink,
        DateTimeOffset createdAt)
    {
        if (applicationId == Guid.Empty)
        {
            throw new DomainException("ApplicationId không được để trống.");
        }

        if (startTime.ToUniversalTime() < createdAt.ToUniversalTime().AddHours(MinimumLeadTimeHours))
        {
            throw new DomainException("BR-03: Thời gian phỏng vấn phải cách hiện tại ít nhất 6 giờ.");
        }

        if (durationMins is not (15 or 30 or 45 or 60))
        {
            throw new DomainException("Thời lượng phỏng vấn chỉ chấp nhận 15, 30, 45 hoặc 60 phút.");
        }

        if (!Enum.IsDefined(mode))
        {
            throw new DomainException("Hình thức phỏng vấn không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(locationOrLink)
            || locationOrLink.Trim().Length > MaximumLocationOrLinkLength)
        {
            throw new DomainException("Địa điểm hoặc liên kết phỏng vấn là bắt buộc và tối đa 500 ký tự.");
        }
    }

    private void EnsureActiveAndUnexpired(DateTimeOffset now)
    {
        if (TokenStatus != TokenStatus.Active)
        {
            throw new DomainException("BR-03: Liên kết đã được sử dụng hoặc không còn hiệu lực.");
        }

        if (now.ToUniversalTime() >= ExpiresAt)
        {
            throw new DomainException("BR-03: Liên kết xác nhận lịch phỏng vấn đã hết hạn.");
        }
    }

    private void AddResponseEvent(InterviewDecision decision, DateTimeOffset occurredAt) =>
        AddDomainEvent(new InterviewRespondedDomainEvent(
            Id,
            ApplicationId,
            decision,
            TokenStatus,
            occurredAt.ToUniversalTime()));

    private void AddScheduledEvent(ExpiringToken token, DateTimeOffset occurredAt) =>
        AddDomainEvent(new InterviewScheduledDomainEvent(
            Id,
            ApplicationId,
            token.RawToken,
            ExpiresAt,
            occurredAt.ToUniversalTime()));

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

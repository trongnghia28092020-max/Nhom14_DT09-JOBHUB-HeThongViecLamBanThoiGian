using JobHub.Domain.Common;
using JobHub.Domain.Jobs.Events;
using JobHub.Domain.ValueObjects;

namespace JobHub.Domain.Jobs;

public sealed class JobPosting : BaseEntity
{
    private JobPosting()
    {
    }

    public JobPosting(
        Guid employerId,
        string title,
        string description,
        string shiftType,
        decimal salaryMin,
        decimal salaryMax,
        string workLocation,
        int headcount,
        DateTimeOffset expireDate,
        DateTimeOffset createdAt)
        : base(createdAt)
    {
        if (employerId == Guid.Empty)
        {
            throw new DomainException("EmployerId không được để trống.");
        }

        EmployerId = employerId;
        Title = Required(title, nameof(title));
        Description = Required(description, nameof(description));
        ShiftType = Required(shiftType, nameof(shiftType));
        WorkLocation = Required(workLocation, nameof(workLocation));
        SetSalary(salaryMin, salaryMax);
        SetHeadcount(headcount);
        SetExpireDate(expireDate, createdAt);
        Status = JobStatus.Draft;
    }

    public Guid EmployerId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public string ShiftType { get; private set; } = string.Empty;

    public decimal SalaryMin { get; private set; }

    public decimal SalaryMax { get; private set; }

    public string WorkLocation { get; private set; } = string.Empty;

    public int Headcount { get; private set; }

    public int HiredCount { get; private set; }

    public JobStatus Status { get; private set; }

    public string? RejectReason { get; private set; }

    public Guid? ApprovedBy { get; private set; }

    public DateTimeOffset? ApprovedAt { get; private set; }

    public DateTimeOffset ExpireDate { get; private set; }

    public bool IsPublicAt(DateTimeOffset now) =>
        Status == JobStatus.Approved
        && ApprovedAt is { } publishedAt
        && now >= publishedAt
        && now <= ExpireDate;

    public bool CanAcceptApplicationsAt(DateTimeOffset now) =>
        IsPublicAt(now) && HiredCount < Headcount;

    public void SubmitForReview(DateTimeOffset now)
    {
        if (Status is not (JobStatus.Draft or JobStatus.Rejected))
        {
            throw new DomainException("BR-01: Chỉ tin nháp hoặc bị từ chối mới có thể gửi duyệt.");
        }

        Status = JobStatus.Pending;
        RejectReason = null;
        ApprovedBy = null;
        ApprovedAt = null;
        MarkUpdated(now);
    }

    public void Approve(Guid adminId, DateTimeOffset now)
    {
        if (Status != JobStatus.Pending)
        {
            throw new DomainException("BR-01: Chỉ có thể duyệt tin ở trạng thái PENDING.");
        }

        if (adminId == Guid.Empty)
        {
            throw new DomainException("AdminId không được để trống.");
        }

        var occurredAt = now.ToUniversalTime();
        Status = JobStatus.Approved;
        ApprovedBy = adminId;
        ApprovedAt = occurredAt;
        RejectReason = null;
        MarkUpdated(occurredAt);
        AddDomainEvent(new JobReviewedDomainEvent(Id, adminId, Status, null, occurredAt));
    }

    public void Reject(Guid adminId, string reason, DateTimeOffset now)
    {
        if (Status != JobStatus.Pending)
        {
            throw new DomainException("BR-01: Chỉ có thể từ chối tin ở trạng thái PENDING.");
        }

        if (adminId == Guid.Empty)
        {
            throw new DomainException("AdminId không được để trống.");
        }

        var rejectReason = ValueObjects.RejectReason.Create(reason);
        var occurredAt = now.ToUniversalTime();
        Status = JobStatus.Rejected;
        RejectReason = rejectReason.Value;
        ApprovedBy = null;
        ApprovedAt = null;
        MarkUpdated(occurredAt);
        AddDomainEvent(new JobReviewedDomainEvent(Id, adminId, Status, RejectReason, occurredAt));
    }

    public void UpdateDetails(
        string title,
        string description,
        string shiftType,
        decimal salaryMin,
        decimal salaryMax,
        string workLocation,
        int headcount,
        DateTimeOffset expireDate,
        DateTimeOffset now)
    {
        var normalizedTitle = Required(title, nameof(title));
        var normalizedDescription = Required(description, nameof(description));
        var normalizedShiftType = Required(shiftType, nameof(shiftType));
        var normalizedWorkLocation = Required(workLocation, nameof(workLocation));
        var salary = SalaryRange.Create(salaryMin, salaryMax);
        ValidateHeadcount(headcount);
        if (headcount < HiredCount)
        {
            throw new DomainException("Headcount không được nhỏ hơn số ứng viên đã tuyển.");
        }

        ValidateExpireDate(expireDate, now);

        var majorChanged = !string.Equals(Title, normalizedTitle, StringComparison.Ordinal)
            || !string.Equals(Description, normalizedDescription, StringComparison.Ordinal)
            || SalaryMin != salary.Minimum
            || SalaryMax != salary.Maximum
            || !string.Equals(WorkLocation, normalizedWorkLocation, StringComparison.Ordinal);

        Title = normalizedTitle;
        Description = normalizedDescription;
        ShiftType = normalizedShiftType;
        SalaryMin = salary.Minimum;
        SalaryMax = salary.Maximum;
        WorkLocation = normalizedWorkLocation;
        Headcount = headcount;
        ExpireDate = expireDate.ToUniversalTime();

        if (HiredCount == Headcount)
        {
            Status = JobStatus.Closed;
        }
        else if (Status == JobStatus.Approved && majorChanged)
        {
            Status = JobStatus.Pending;
            ApprovedBy = null;
            ApprovedAt = null;
        }

        MarkUpdated(now);
    }

    public bool CloseIfExpired(DateTimeOffset now)
    {
        if (Status != JobStatus.Approved || now < ExpireDate)
        {
            return false;
        }

        Close(now);
        return true;
    }

    public void RecordHire(DateTimeOffset now)
    {
        if (Status is not (JobStatus.Approved or JobStatus.Closed))
        {
            throw new DomainException("BR-06: Chỉ có thể ghi nhận tuyển dụng cho tin đã duyệt.");
        }

        if (HiredCount >= Headcount)
        {
            throw new DomainException("BR-06: Số ứng viên được tuyển đã đạt chỉ tiêu.");
        }

        HiredCount++;
        if (HiredCount == Headcount)
        {
            Close(now);
        }
        else
        {
            MarkUpdated(now);
        }
    }

    private void Close(DateTimeOffset now)
    {
        Status = JobStatus.Closed;
        MarkUpdated(now);
    }

    private void SetSalary(decimal salaryMin, decimal salaryMax)
    {
        var salary = SalaryRange.Create(salaryMin, salaryMax);
        SalaryMin = salary.Minimum;
        SalaryMax = salary.Maximum;
    }

    private void SetHeadcount(int headcount)
    {
        ValidateHeadcount(headcount);
        Headcount = headcount;
    }

    private void SetExpireDate(DateTimeOffset expireDate, DateTimeOffset now)
    {
        ValidateExpireDate(expireDate, now);
        ExpireDate = expireDate.ToUniversalTime();
    }

    private static void ValidateHeadcount(int headcount)
    {
        if (headcount < 1)
        {
            throw new DomainException("BR-06: Headcount phải lớn hơn hoặc bằng 1.");
        }
    }

    private static void ValidateExpireDate(DateTimeOffset expireDate, DateTimeOffset now)
    {
        if (expireDate.ToUniversalTime() <= now.ToUniversalTime())
        {
            throw new DomainException("Ngày hết hạn nhận hồ sơ phải ở tương lai.");
        }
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

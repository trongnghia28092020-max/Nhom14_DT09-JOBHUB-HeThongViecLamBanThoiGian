using JobHub.Domain.Common;

namespace JobHub.Domain.ValueObjects;

public sealed record SalaryRange
{
    private SalaryRange(decimal minimum, decimal maximum)
    {
        Minimum = minimum;
        Maximum = maximum;
    }

    public decimal Minimum { get; }

    public decimal Maximum { get; }

    public static SalaryRange Create(decimal minimum, decimal maximum)
    {
        if (minimum < 0 || maximum < 0)
        {
            throw new DomainException("Mức lương không được nhỏ hơn 0.");
        }

        if (minimum > maximum)
        {
            throw new DomainException("Mức lương tối thiểu không được lớn hơn mức lương tối đa.");
        }

        return new SalaryRange(minimum, maximum);
    }
}

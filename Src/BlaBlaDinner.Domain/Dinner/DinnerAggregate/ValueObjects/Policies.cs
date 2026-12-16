using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>
/// Booking mode. Approval timeout defaults to 24 h; the evaluator caps it at 6 h before start.
/// </summary>
public sealed class BookingPolicy : ValueObject
{
    public const int DefaultApprovalTimeoutHours = 24;
    public const int MaxApprovalTimeoutHours = 720;

    public BookingMode Mode { get; }
    public int ApprovalTimeoutHours { get; }

    private BookingPolicy(BookingMode mode, int approvalTimeoutHours)
    {
        Mode = mode;
        ApprovalTimeoutHours = approvalTimeoutHours;
    }

    public static BookingPolicy Create(BookingMode mode, int? approvalTimeoutHours = null)
    {
        var hours = approvalTimeoutHours ?? DefaultApprovalTimeoutHours;
        if (hours < 1 || hours > MaxApprovalTimeoutHours)
        {
            throw new ArgumentException(
                $"Approval timeout must be between 1 and {MaxApprovalTimeoutHours} hours.",
                nameof(approvalTimeoutHours));
        }

        return new BookingPolicy(mode, hours);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Mode;
        yield return ApprovalTimeoutHours;
    }
}

/// <summary>Cancellation policy; freeCancellationHoursBeforeStart drives the guest late flag.</summary>
public sealed class CancellationPolicy : ValueObject
{
    public CancellationPolicyType Type { get; }
    public int FreeCancellationHoursBeforeStart { get; }

    private CancellationPolicy(CancellationPolicyType type, int freeCancellationHoursBeforeStart)
    {
        Type = type;
        FreeCancellationHoursBeforeStart = freeCancellationHoursBeforeStart;
    }

    public static CancellationPolicy Create(CancellationPolicyType type, int freeCancellationHoursBeforeStart)
    {
        if (freeCancellationHoursBeforeStart < 0)
        {
            throw new ArgumentException(
                "Free cancellation hours cannot be negative.",
                nameof(freeCancellationHoursBeforeStart));
        }

        return new CancellationPolicy(type, freeCancellationHoursBeforeStart);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Type;
        yield return FreeCancellationHoursBeforeStart;
    }
}

using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.Services;

/// <summary>
/// Converts a cancellation policy into the deadline used by the Booking context to set the
/// guest's `late` flag. Shared by cancellation and no-show decisions.
/// </summary>
public static class CancellationPolicyEvaluator
{
    public static DateTime FreeCancellationDeadlineUtc(
        CancellationPolicy policy,
        DateTime startAtUtc) =>
        startAtUtc.AddHours(-policy.FreeCancellationHoursBeforeStart);

    public static bool IsLate(CancellationPolicy policy, DateTime cancelledAtUtc, DateTime startAtUtc) =>
        cancelledAtUtc > FreeCancellationDeadlineUtc(policy, startAtUtc);
}

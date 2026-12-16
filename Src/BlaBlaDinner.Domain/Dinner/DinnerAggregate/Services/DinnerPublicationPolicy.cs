using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.Services;

/// <summary>
/// I-DIN-5: publication requires an ACTIVE menu snapshot, a full venue, capacity, price and
/// startAt ≥ now + 12h. Kept as a domain service because the decision spans several concepts.
/// </summary>
public static class DinnerPublicationPolicy
{
    public const int MinimumLeadTimeHours = 12;

    public static void EnsurePublishable(
        DinnerSchedule? schedule,
        Venue? venue,
        Capacity? capacity,
        Pricing? pricing,
        MenuSnapshot? snapshot,
        bool menuIsActive,
        DateTime utcNow)
    {
        if (!menuIsActive || snapshot is null)
        {
            throw new InvalidOperationException(
                "MENU_NOT_ACTIVE: publication requires an ACTIVE menu snapshot.");
        }

        if (venue is null)
        {
            throw new InvalidOperationException("VENUE_INCOMPLETE: a full venue is required.");
        }

        if (capacity is null)
        {
            throw new InvalidOperationException("CAPACITY_REQUIRED: capacity must be configured.");
        }

        if (pricing is null)
        {
            throw new InvalidOperationException("PRICE_REQUIRED: pricing must be configured.");
        }

        if (schedule is null)
        {
            throw new InvalidOperationException("SCHEDULE_REQUIRED: a schedule must be configured.");
        }

        if (schedule.StartAtUtc < utcNow.AddHours(MinimumLeadTimeHours))
        {
            throw new InvalidOperationException(
                $"DINNER_TOO_SOON: startAt must be at least {MinimumLeadTimeHours}h away.");
        }
    }
}

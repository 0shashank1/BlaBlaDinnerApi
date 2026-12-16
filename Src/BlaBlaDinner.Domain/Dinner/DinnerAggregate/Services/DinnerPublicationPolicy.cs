using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.Services;

/// <summary>
/// I-DIN-5: publication requires an ACTIVE menu snapshot, a full venue, capacity, price and
/// startAt ≥ now + 12h. Kept as a domain service because the decision spans several concepts.
/// </summary>
public static class DinnerPublicationPolicy
{
    public const int MinimumLeadTimeHours = 12;

    public static ErrorOr<Success> EnsurePublishable(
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
            return Errors.Dinner.PublicationIncomplete(
                "MENU_NOT_ACTIVE: publication requires an ACTIVE menu snapshot.");
        }

        if (venue is null)
        {
            return Errors.Dinner.PublicationIncomplete("VENUE_INCOMPLETE: a full venue is required.");
        }

        if (capacity is null)
        {
            return Errors.Dinner.PublicationIncomplete("CAPACITY_REQUIRED: capacity must be configured.");
        }

        if (pricing is null)
        {
            return Errors.Dinner.PublicationIncomplete("PRICE_REQUIRED: pricing must be configured.");
        }

        if (schedule is null)
        {
            return Errors.Dinner.PublicationIncomplete("SCHEDULE_REQUIRED: a schedule must be configured.");
        }

        if (schedule.StartAtUtc < utcNow.AddHours(MinimumLeadTimeHours))
        {
            return Errors.Dinner.PublicationIncomplete(
                $"DINNER_TOO_SOON: startAt must be at least {MinimumLeadTimeHours}h away.");
        }

        return Result.Success;
    }
}

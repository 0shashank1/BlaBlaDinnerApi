using BlaBlaDinner.Domain.Booking.BookingAggregate.Entities;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Booking;

public class BookingValueObjectTests
{
    private static readonly DateTime Now = BookingTestData.Now;

    [Fact]
    public void SlotCount_Create_RequiresAtLeastOne()
    {
        var valid = SlotCount.Create(1);
        var invalid = SlotCount.Create(0);

        Assert.False(valid.IsError);
        Assert.Equal(1, valid.Value.Value);
        Assert.Equal(SlotCount.Rehydrate(2), SlotCount.Create(2).Value);
        Assert.True(invalid.IsError);
        Assert.Equal("Booking.Invalid", invalid.FirstError.Code);
    }

    [Fact]
    public void GuestNote_Create_TrimsAndValidatesLength()
    {
        var valid = GuestNote.Create("  no peanuts  ");
        var missing = GuestNote.Create(" ");
        var tooLong = GuestNote.Create(new string('a', GuestNote.MaxLength + 1));

        Assert.False(valid.IsError);
        Assert.Equal("no peanuts", valid.Value.Value);
        Assert.Equal("Booking.Required", missing.FirstError.Code);
        Assert.Equal("Booking.Invalid", tooLong.FirstError.Code);
    }

    [Fact]
    public void Attendee_Create_TrimsFieldsAndValidatesDisplayName()
    {
        var valid = Attendee.Create(AttendeeId.CreateUnique(), "  Alex  ", "  vegan  ", isPrimary: true);
        var blank = Attendee.Create(AttendeeId.CreateUnique(), " ", null, false);
        var tooLong = Attendee.Create(AttendeeId.CreateUnique(), new string('a', 201), null, false);

        Assert.False(valid.IsError);
        Assert.Equal("Alex", valid.Value.DisplayName);
        Assert.Equal("vegan", valid.Value.DietaryNote);
        Assert.True(valid.Value.IsPrimary);
        Assert.Equal("Booking.Invalid", blank.FirstError.Code);
        Assert.Equal("Booking.Invalid", tooLong.FirstError.Code);
    }

    [Fact]
    public void ApprovalDeadline_Create_RequiresFutureInstantAndDetectsExpiryAtBoundary()
    {
        var deadline = ApprovalDeadline.Create(Now.AddHours(2), Now);
        var invalid = ApprovalDeadline.Create(Now, Now);

        Assert.False(deadline.IsError);
        Assert.Equal(Now.AddHours(2), deadline.Value.ExpiresAtUtc);
        Assert.False(deadline.Value.HasPassed(Now.AddHours(2).AddTicks(-1)));
        Assert.True(deadline.Value.HasPassed(Now.AddHours(2)));
        Assert.Equal("Booking.ApprovalDeadlineInvalid", invalid.FirstError.Code);
    }

    [Fact]
    public void CancellationPolicy_IsLate_UsesStrictThresholdFromSnapshot()
    {
        var policy = CancellationPolicy.Create(CancellationPolicyType.Moderate, 24).Value;
        var start = Now.AddDays(2);
        var threshold = start.AddHours(-24);

        Assert.False(policy.IsLate(threshold, start));
        Assert.True(policy.IsLate(threshold.AddMinutes(1), start));
        Assert.Equal(
            "Booking.CancellationPolicyInvalid",
            CancellationPolicy.Create(CancellationPolicyType.Flexible, -1).FirstError.Code);
    }

    [Fact]
    public void DinnerTiming_Create_ValidatesTimeZoneAndCancellableBoundary()
    {
        var timing = DinnerTiming.Create(Now.AddDays(1), "  Asia/Kolkata  ");
        var start = Now.AddDays(1);

        Assert.False(timing.IsError);
        Assert.Equal("Asia/Kolkata", timing.Value.TimeZone);
        Assert.True(timing.Value.IsCancellable(start.AddTicks(-1)));
        Assert.False(timing.Value.IsCancellable(start));
        Assert.Equal("Booking.DinnerTimingInvalid", DinnerTiming.Create(start, " ").FirstError.Code);
        Assert.Equal("Booking.DinnerTimingInvalid", DinnerTiming.Create(start, new string('a', 65)).FirstError.Code);
    }

    [Fact]
    public void Decision_Create_TrimsReasonAndRejectsOverlongReason()
    {
        var withReason = Decision.Create(Now, DecisionBy.Host, "  not a match  ");
        var withoutReason = Decision.Create(Now, DecisionBy.System, "   ");
        var tooLong = Decision.Create(Now, DecisionBy.Guest, new string('a', 1001));

        Assert.False(withReason.IsError);
        Assert.Equal("not a match", withReason.Value.Reason);
        Assert.Null(withoutReason.Value.Reason);
        Assert.Equal("Booking.Invalid", tooLong.FirstError.Code);
    }

    [Fact]
    public void CancellationInfo_Create_TrimsReasonAndPreservesLateFlag()
    {
        var info = CancellationInfo.Create(Now, DecisionBy.Guest, "  plans changed  ", late: true);

        Assert.False(info.IsError);
        Assert.Equal("plans changed", info.Value.Reason);
        Assert.True(info.Value.Late);
        Assert.Equal(
            "Booking.Invalid",
            CancellationInfo.Create(Now, DecisionBy.Guest, new string('a', 1001), false).FirstError.Code);
    }

    [Fact]
    public void PriceBasis_Create_ValidatesPricingVersionAndRates()
    {
        var price = Money.Create(1500, "INR").Value;
        var valid = PriceBasis.Create(price, 1, 0.05m, 0.18m);

        Assert.False(valid.IsError);
        Assert.Equal(price, valid.Value.PricePerSlot);

        Assert.Equal("Booking.PriceBasisInvalid", PriceBasis.Create(price, 0, 0.05m, 0.18m).FirstError.Code);
        Assert.Equal("Booking.PriceBasisInvalid", PriceBasis.Create(price, 1, -0.01m, 0.18m).FirstError.Code);
        Assert.Equal("Booking.PriceBasisInvalid", PriceBasis.Create(price, 1, 0.05m, 1.01m).FirstError.Code);
    }

    [Fact]
    public void Identifiers_UniqueCreatorsAndEmptyGuardsWork()
    {
        Assert.NotEqual(Guid.Empty, BookingId.CreateUnique().Value);
        Assert.NotEqual(Guid.Empty, AttendeeId.CreateUnique().Value);
        Assert.NotEqual(Guid.Empty, BillId.CreateUnique().Value);

        var value = Guid.NewGuid();
        Assert.Equal(BookingId.Create(value).Value, BookingId.Rehydrate(value));
        Assert.Equal(AttendeeId.Create(value).Value, AttendeeId.Rehydrate(value));
        Assert.Equal(BillId.Create(value).Value, BillId.Rehydrate(value));

        Assert.True(BookingId.Create(Guid.Empty).IsError);
        Assert.True(AttendeeId.Create(Guid.Empty).IsError);
        Assert.True(BillId.Create(Guid.Empty).IsError);
        Assert.True(DinnerId.Create(Guid.Empty).IsError);
        Assert.True(HostId.Create(Guid.Empty).IsError);
        Assert.True(GuestId.Create(Guid.Empty).IsError);
        Assert.True(MenuId.Create(Guid.Empty).IsError);
    }

    [Fact]
    public void BookingStatus_ActiveAndTerminalFlagsMatchLifecycle()
    {
        Assert.True(BookingStatus.Requested.IsActive);
        Assert.True(BookingStatus.PendingHostApproval.IsActive);
        Assert.True(BookingStatus.Confirmed.IsActive);
        Assert.True(BookingStatus.Completed.IsTerminal);
        Assert.True(BookingStatus.CancelledByGuest.IsTerminal);
        Assert.True(BookingStatus.NoShow.IsTerminal);
        Assert.False(BookingStatus.Requested.IsTerminal);
        Assert.False(BookingStatus.Completed.IsActive);
    }
}

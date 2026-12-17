using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Events;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BookingAggregate = BlaBlaDinner.Domain.Booking.BookingAggregate.Booking;

namespace BlaBlaDinner.Domain.UnitTests.Booking;

public class BookingLifecycleTests
{
    private static readonly DateTime Now = BookingTestData.Now;

    [Fact]
    public void AwaitHostApproval_FromRequested_SetsPendingAndDeadline()
    {
        var booking = CreateRequested(out _, out _, bookingMode: "REQUIRES_APPROVAL");
        var deadline = ApprovalDeadline.Create(Now.AddHours(2), Now).Value;

        var result = booking.AwaitHostApproval(deadline, Now.AddMinutes(1));

        Assert.False(result.IsError);
        Assert.Equal(BookingStatus.PendingHostApproval, booking.Status);
        Assert.Equal(deadline, booking.ApprovalDeadline);
        var evt = Assert.IsType<BookingAwaitingApproval>(booking.DomainEvents.Last());
        Assert.Equal(deadline.ExpiresAtUtc, evt.ExpiresAtUtc);
    }

    [Fact]
    public void AwaitHostApproval_WhenAlreadyConfirmed_ReturnsNotRequested()
    {
        var booking = CreateConfirmed(out _, out _);
        var deadline = ApprovalDeadline.Create(Now.AddHours(2), Now).Value;

        var result = booking.AwaitHostApproval(deadline, Now.AddMinutes(2));

        Assert.Equal("Booking.NotRequested", result.FirstError.Code);
    }

    [Fact]
    public void Confirm_FromRequestedBySystem_ConfirmsAndClearsDeadline()
    {
        var booking = CreateRequested(out _, out var guestId);

        var result = booking.Confirm(DecisionBy.System, guestId, Now.AddMinutes(1));

        Assert.False(result.IsError);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(DecisionBy.System, booking.Decision!.DecidedBy);
        Assert.Null(booking.ApprovalDeadline);
        var evt = Assert.IsType<BookingConfirmed>(booking.DomainEvents.Last());
        Assert.Equal("SYSTEM", evt.DecidedBy);
    }

    [Fact]
    public void Confirm_ByHost_RequiresHostActor()
    {
        var booking = CreateRequested(out var offer, out var guestId);

        var wrongActor = booking.Confirm(DecisionBy.Host, guestId, Now.AddMinutes(1));
        Assert.Equal("Booking.NotHost", wrongActor.FirstError.Code);
        Assert.Equal(BookingStatus.Requested, booking.Status);

        var correctActor = booking.Confirm(DecisionBy.Host, offer.HostId.Value, Now.AddMinutes(2));
        Assert.False(correctActor.IsError);
        Assert.Equal(DecisionBy.Host, booking.Decision!.DecidedBy);
        Assert.Equal("HOST", Assert.IsType<BookingConfirmed>(booking.DomainEvents.Last()).DecidedBy);
    }

    [Fact]
    public void Confirm_FromPendingByHost_ConfirmsAndClearsDeadline()
    {
        var booking = CreatePending(out var offer, out _);

        var result = booking.Confirm(DecisionBy.Host, offer.HostId.Value, Now.AddMinutes(30));

        Assert.False(result.IsError);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Null(booking.ApprovalDeadline);
    }

    [Fact]
    public void Confirm_WhenTerminal_ReturnsTerminal()
    {
        var booking = CreateConfirmed(out _, out var guestId);
        Assert.False(booking.Complete(Now.AddMinutes(2)).IsError);

        var result = booking.Confirm(DecisionBy.System, guestId, Now.AddMinutes(3));

        Assert.Equal("Booking.Terminal", result.FirstError.Code);
    }

    [Fact]
    public void Reject_ByHost_TrimsReasonAndRecordsDecision()
    {
        var booking = CreateRequested(out var offer, out var guestId);

        var wrongActor = booking.Reject("  no  ", DecisionBy.Host, guestId, Now.AddMinutes(1));
        Assert.Equal("Booking.NotHost", wrongActor.FirstError.Code);

        var result = booking.Reject("  not a match  ", DecisionBy.Host, offer.HostId.Value, Now.AddMinutes(2));

        Assert.False(result.IsError);
        Assert.Equal(BookingStatus.Rejected, booking.Status);
        Assert.Equal("not a match", booking.Decision!.Reason);
        Assert.Null(booking.ApprovalDeadline);
        var evt = Assert.IsType<BookingRejected>(booking.DomainEvents.Last());
        Assert.Equal("not a match", evt.Reason);
        Assert.Equal("HOST", evt.DecidedBy);
    }

    [Fact]
    public void Reject_WhenConfirmed_ReturnsNotRejectable()
    {
        var booking = CreateConfirmed(out _, out _);

        var result = booking.Reject("too late", DecisionBy.Host, Guid.NewGuid(), Now.AddMinutes(2));

        Assert.Equal("Booking.NotRejectable", result.FirstError.Code);
    }

    [Fact]
    public void Expire_AtDeadlineBoundary_ExpiresBooking()
    {
        var booking = CreatePending(out _, out _);

        var result = booking.Expire(Now.AddHours(2));

        Assert.False(result.IsError);
        Assert.Equal(BookingStatus.Expired, booking.Status);
        Assert.Equal("Approval deadline expired.", booking.Decision!.Reason);
        Assert.Null(booking.ApprovalDeadline);
        Assert.IsType<BookingExpired>(booking.DomainEvents.Last());
    }

    [Fact]
    public void Expire_BeforeDeadline_ReturnsDeadlineNotReached()
    {
        var booking = CreatePending(out _, out _);

        var result = booking.Expire(Now.AddHours(1));

        Assert.Equal("Booking.DeadlineNotReached", result.FirstError.Code);
    }

    [Fact]
    public void Expire_FromRequested_ReturnsNotPending()
    {
        var booking = CreateRequested(out _, out _);

        var result = booking.Expire(Now.AddHours(1));

        Assert.Equal("Booking.NotPending", result.FirstError.Code);
    }

    [Fact]
    public void CancelByGuest_WhenOnTime_CancelsWithoutBillNote()
    {
        var booking = CreateConfirmed(out _, out var guestId);
        var lineCount = booking.Bill.Lines.Count;

        var result = booking.CancelByGuest(guestId, Now.AddMinutes(1), "  plans changed  ");

        Assert.False(result.IsError);
        Assert.Equal(BookingStatus.CancelledByGuest, booking.Status);
        Assert.False(booking.Cancellation!.Late);
        Assert.Equal("plans changed", booking.Cancellation.Reason);
        Assert.Equal(lineCount, booking.Bill.Lines.Count);
        Assert.False(Assert.IsType<BookingCancelledByGuest>(booking.DomainEvents.Last()).Late);
    }

    [Fact]
    public void CancelByGuest_WhenLate_AddsInformationalNoteWithoutChangingTotal()
    {
        var booking = CreateConfirmed(out _, out var guestId);
        var total = booking.Bill.Total.Amount;
        var lateAt = Now.AddDays(1).AddMinutes(1);

        var result = booking.CancelByGuest(guestId, lateAt);

        Assert.False(result.IsError);
        Assert.True(booking.Cancellation!.Late);
        Assert.Equal(1, booking.Bill.Lines.Count(line => line.Code == BillLineCode.LateCancellationNote));
        Assert.Equal(total, booking.Bill.Total.Amount);
        Assert.True(Assert.IsType<BookingCancelledByGuest>(booking.DomainEvents.Last()).Late);
    }

    [Fact]
    public void CancelByGuest_WithWrongActor_ReturnsNotGuest()
    {
        var booking = CreateConfirmed(out _, out _);

        var result = booking.CancelByGuest(Guid.NewGuid(), Now.AddMinutes(1));

        Assert.Equal("Booking.NotGuest", result.FirstError.Code);
    }

    [Fact]
    public void CancelByGuest_FromRequested_ReturnsNotCancellable()
    {
        var booking = CreateRequested(out _, out var guestId);

        var result = booking.CancelByGuest(guestId, Now.AddMinutes(1));

        Assert.Equal("Booking.NotCancellable", result.FirstError.Code);
    }

    [Fact]
    public void CancelByGuest_AtDinnerStart_ReturnsStarted()
    {
        var booking = CreateConfirmed(out var offer, out var guestId);

        var result = booking.CancelByGuest(guestId, offer.StartAtUtc);

        Assert.Equal("Booking.Started", result.FirstError.Code);
    }

    [Fact]
    public void CancelByHost_FromConfirmed_CancelsWithoutGuestPenalty()
    {
        var booking = CreateConfirmed(out _, out _);

        var result = booking.CancelByHost("  host unavailable  ", Now.AddMinutes(1));

        Assert.False(result.IsError);
        Assert.Equal(BookingStatus.CancelledByHost, booking.Status);
        Assert.False(booking.Cancellation!.Late);
        Assert.Equal("host unavailable", booking.Cancellation.Reason);
        var evt = Assert.IsType<BookingCancelledByHost>(booking.DomainEvents.Last());
        Assert.Equal("host unavailable", evt.Reason);
    }

    [Fact]
    public void CancelByHost_FromRequested_ReturnsNotConfirmed()
    {
        var booking = CreateRequested(out _, out _);

        var result = booking.CancelByHost("host unavailable", Now.AddMinutes(1));

        Assert.Equal("Booking.NotConfirmed", result.FirstError.Code);
    }

    [Fact]
    public void RecordNoShow_ByHost_RecordsDecision()
    {
        var booking = CreateConfirmed(out var offer, out _);

        var result = booking.RecordNoShow(offer.HostId.Value, Now.AddDays(2));

        Assert.False(result.IsError);
        Assert.Equal(BookingStatus.NoShow, booking.Status);
        Assert.Equal("Guest did not attend.", booking.Decision!.Reason);
        Assert.IsType<NoShowRecorded>(booking.DomainEvents.Last());
    }

    [Fact]
    public void RecordNoShow_ByNonHost_ReturnsNotHost()
    {
        var booking = CreateConfirmed(out _, out _);

        var result = booking.RecordNoShow(Guid.NewGuid(), Now.AddDays(2));

        Assert.Equal("Booking.NotHost", result.FirstError.Code);
    }

    [Fact]
    public void Complete_FromConfirmed_CompletesAndMakesTerminal()
    {
        var booking = CreateConfirmed(out _, out var guestId);

        var result = booking.Complete(Now.AddDays(2));
        var second = booking.Confirm(DecisionBy.System, guestId, Now.AddDays(2).AddMinutes(1));

        Assert.False(result.IsError);
        Assert.Equal(BookingStatus.Completed, booking.Status);
        Assert.Equal("Dinner completed.", booking.Decision!.Reason);
        Assert.IsType<BookingCompleted>(booking.DomainEvents.Last());
        Assert.Equal("Booking.Terminal", second.FirstError.Code);
    }

    [Fact]
    public void Complete_FromRequested_ReturnsNotConfirmed()
    {
        var booking = CreateRequested(out _, out _);

        var result = booking.Complete(Now.AddDays(2));

        Assert.Equal("Booking.NotConfirmed", result.FirstError.Code);
    }

    [Fact]
    public void PullDomainEvents_ReturnsEventsAndClearsBuffer()
    {
        var booking = CreateRequested(out _, out _);

        var events = booking.PullDomainEvents();

        Assert.IsType<BookingRequested>(Assert.Single(events));
        Assert.Empty(booking.DomainEvents);
    }

    private static BookingAggregate CreateRequested(
        out BlaBlaDinner.Domain.Booking.BookingAggregate.DinnerOffer offer,
        out Guid guestId,
        string bookingMode = "INSTANT") =>
        BookingTestData.CreateRequestedBooking(out offer, out guestId, bookingMode: bookingMode);

    private static BookingAggregate CreatePending(
        out BlaBlaDinner.Domain.Booking.BookingAggregate.DinnerOffer offer,
        out Guid guestId)
    {
        var booking = CreateRequested(out offer, out guestId, bookingMode: "REQUIRES_APPROVAL");
        var deadline = ApprovalDeadline.Create(Now.AddHours(2), Now).Value;
        Assert.False(booking.AwaitHostApproval(deadline, Now.AddMinutes(1)).IsError);
        return booking;
    }

    private static BookingAggregate CreateConfirmed(
        out BlaBlaDinner.Domain.Booking.BookingAggregate.DinnerOffer offer,
        out Guid guestId)
    {
        var booking = CreateRequested(out offer, out guestId);
        Assert.False(booking.Confirm(DecisionBy.System, guestId, Now.AddMinutes(1)).IsError);
        return booking;
    }
}


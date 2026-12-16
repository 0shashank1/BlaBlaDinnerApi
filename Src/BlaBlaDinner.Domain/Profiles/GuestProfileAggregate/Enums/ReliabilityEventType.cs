namespace BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.Enums;

/// <summary>Booking events that update guest reliability (policy P18).</summary>
public enum ReliabilityEventType
{
    BookingCompleted,
    BookingCancelledByGuestLate,
    NoShowRecorded
}

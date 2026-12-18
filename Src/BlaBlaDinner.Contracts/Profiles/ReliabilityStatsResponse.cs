namespace BlaBlaDinner.Contracts.Profiles;

public record ReliabilityStatsResponse(int CompletedBookings, int LateCancellations, int NoShows);

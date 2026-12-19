using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence;

public class BlaBlaDinnerDbContext(DbContextOptions<BlaBlaDinnerDbContext> options)
    : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts { get; set; } = null!;
    public DbSet<HostProfile> HostProfiles { get; set; } = null!;
    public DbSet<GuestProfile> GuestProfiles { get; set; } = null!;
    public DbSet<GuestProfileReliabilityInboxEntry> GuestProfileReliabilityInbox { get; set; } = null!;
    public DbSet<Menu> Menus { get; set; } = null!;
    public DbSet<Dinner> Dinners { get; set; } = null!;
    public DbSet<Booking> Bookings { get; set; } = null!;
    public DbSet<ReviewOpportunity> ReviewOpportunities { get; set; } = null!;
    public DbSet<Review> Reviews { get; set; } = null!;
    public DbSet<RatingSummary> RatingSummaries { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BlaBlaDinnerDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence;

public class BlaBlaDinnerDbContext(DbContextOptions<BlaBlaDinnerDbContext> options)
    : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BlaBlaDinnerDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

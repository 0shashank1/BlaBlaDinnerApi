using BlaBlaDinner.Domain.MenuAggregate;
using BlaBlaDinner.Domain.UserAggregate;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence;

public class BlaBlaDinnerDbContext(DbContextOptions<BlaBlaDinnerDbContext> options)
    : DbContext(options)
{
    public DbSet<Menu> Menus { get; set; } = null!;

    public DbSet<User> Users { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BlaBlaDinnerDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

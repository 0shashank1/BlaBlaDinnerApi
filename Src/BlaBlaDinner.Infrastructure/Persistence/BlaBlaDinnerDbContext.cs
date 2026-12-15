using BlaBlaDinner.Domain.MenuAggregate;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence;

public class BlaBlaDinnerDbContext(DbContextOptions<BlaBlaDinnerDbContext> options)
    : DbContext (options)
{

    public DbSet<Menu> Menus { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BlaBlaDinnerDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

}

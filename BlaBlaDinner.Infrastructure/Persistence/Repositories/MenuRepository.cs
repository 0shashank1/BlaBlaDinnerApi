using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.MenuAggregate;
using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public class MenuRepository(BlaBlaDinnerDbContext dbContext): IMenuRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;


    public void Add(Menu menu)
    {
        _dbContext.Add(menu);
        _dbContext.SaveChanges();
    }


}

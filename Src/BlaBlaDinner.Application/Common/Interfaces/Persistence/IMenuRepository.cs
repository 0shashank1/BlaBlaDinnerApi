using BlaBlaDinner.Domain.MenuAggregate;
using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

public interface IMenuRepository
{
    void Add(Menu menu);
}

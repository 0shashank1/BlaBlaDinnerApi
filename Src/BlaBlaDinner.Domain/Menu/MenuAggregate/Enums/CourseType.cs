using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;

public sealed class CourseType : Enumeration
{
    public static readonly CourseType Starter = new(1, "STARTER");
    public static readonly CourseType Main = new(2, "MAIN");
    public static readonly CourseType Dessert = new(3, "DESSERT");
    public static readonly CourseType Beverage = new(4, "BEVERAGE");
    public static readonly CourseType Other = new(5, "OTHER");

    private CourseType(int id, string name) : base(id, name)
    {
    }
}

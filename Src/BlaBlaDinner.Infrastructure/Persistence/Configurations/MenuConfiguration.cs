using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Entities;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for the Menu aggregate (I-MNU-1..8). Sections and items are owned children
/// with typed ids and value-object converters; dietary tags and allergens are Postgres arrays.
/// MenuSnapshot is a read model copied into Dinner at publish time and is never stored here.
/// Domain events are deliberately not mapped.
/// </summary>
public sealed class MenuConfiguration : IEntityTypeConfiguration<Menu>
{
    public void Configure(EntityTypeBuilder<Menu> builder)
    {
        builder.ToTable("Menus");

        builder.HasKey(menu => menu.Id);
        builder.Property(menu => menu.Id)
            .ValueGeneratedNever()
            .HasConversion(id => id.Value, value => MenuId.Create(value));

        builder.Property(menu => menu.HostId)
            .HasColumnName("HostId")
            .IsRequired()
            .HasConversion(id => id.Value, value => HostId.Create(value));

        builder.HasIndex(menu => new { menu.HostId, menu.Status })
            .HasDatabaseName("IX_Menus_HostId_Status");

        builder.Property(menu => menu.Title)
            .HasColumnName("Title")
            .HasMaxLength(MenuTitle.MaxLength)
            .IsRequired()
            .HasConversion(title => title.Value, value => MenuTitle.Create(value));

        builder.Property(menu => menu.Description)
            .HasColumnName("Description")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(menu => menu.Cuisine)
            .HasColumnName("Cuisine")
            .HasMaxLength(200)
            .IsRequired()
            .HasConversion(cuisine => cuisine.Value, value => Cuisine.Create(value));

        builder.Property(menu => menu.Status)
            .HasColumnName("Status")
            .HasMaxLength(20)
            .IsRequired()
            .HasConversion(status => status.Name, name => ParseMenuStatus(name));

        builder.Property(menu => menu.ClonedFrom)
            .HasColumnName("ClonedFrom")
            .HasConversion<Guid?>(
                id => id == null ? null : id.Value,
                value => value == null ? null : MenuId.Create(value.Value));

        // Optimistic concurrency for SaveAsync(menu, expectedVersion).
        builder.Property(menu => menu.Version)
            .HasColumnName("Version")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(menu => menu.CreatedAtUtc)
            .HasColumnName("CreatedAtUtc")
            .IsRequired();
        builder.Property(menu => menu.UpdatedAtUtc)
            .HasColumnName("UpdatedAtUtc")
            .IsRequired();

        builder.OwnsMany(menu => menu.Sections, sections =>
        {
            sections.ToTable("MenuSections");
            sections.WithOwner().HasForeignKey("MenuId");
            sections.HasKey(section => section.Id);

            sections.Property(section => section.Id)
                .ValueGeneratedNever()
                .HasConversion(id => id.Value, value => MenuSectionId.Create(value));

            sections.Property(section => section.Name)
                .HasColumnName("Name")
                .HasMaxLength(200)
                .IsRequired();

            sections.Property(section => section.CourseType)
                .HasColumnName("CourseType")
                .HasMaxLength(20)
                .IsRequired()
                .HasConversion(type => type.Name, name => ParseCourseType(name));

            sections.Property(section => section.Description)
                .HasColumnName("Description")
                .HasColumnType("text");

            sections.Property(section => section.DisplayOrder)
                .HasColumnName("DisplayOrder")
                .IsRequired()
                .HasConversion(order => order.Value, value => DisplayOrder.Create(value));

            sections.HasIndex("MenuId");
            sections.HasIndex("MenuId", "DisplayOrder")
                .HasDatabaseName("UX_MenuSections_MenuId_DisplayOrder")
                .IsUnique();

            sections.OwnsMany(section => section.Items, items =>
            {
                items.ToTable("MenuItems");
                items.WithOwner().HasForeignKey("MenuSectionId");
                items.HasKey(item => item.Id);

                items.Property(item => item.Id)
                    .ValueGeneratedNever()
                    .HasConversion(id => id.Value, value => MenuItemId.Create(value));

                items.Property(item => item.Name)
                    .HasColumnName("Name")
                    .HasMaxLength(200)
                    .IsRequired();

                items.Property(item => item.Description)
                    .HasColumnName("Description")
                    .HasColumnType("text")
                    .IsRequired();

                items.Property(item => item.DisplayOrder)
                    .HasColumnName("DisplayOrder")
                    .IsRequired()
                    .HasConversion(order => order.Value, value => DisplayOrder.Create(value));

                items.Property(item => item.DietaryTags)
                    .HasColumnName("DietaryTags")
                    .IsRequired()
                    .HasConversion(
                        tags => tags.Select(tag => tag.Name).ToArray(),
                        names => names.Select(ParseDietaryTag).ToArray());

                items.Property(item => item.Allergens)
                    .HasColumnName("Allergens")
                    .IsRequired()
                    .HasConversion(
                        allergens => allergens.Select(allergen => allergen.Name).ToArray(),
                        names => names.Select(ParseAllergen).ToArray());

                items.Property(item => item.SpiceLevel)
                    .HasColumnName("SpiceLevel")
                    .HasMaxLength(20)
                    .IsRequired()
                    .HasConversion(level => level.Name, name => ParseSpiceLevel(name));

                items.HasIndex("MenuSectionId");
                items.HasIndex("MenuSectionId", "DisplayOrder")
                    .HasDatabaseName("UX_MenuItems_MenuSectionId_DisplayOrder")
                    .IsUnique();
            });

            sections.Navigation(section => section.Items)
                .HasField("_items")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Navigation(menu => menu.Sections)
            .HasField("_sections")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // In-memory only; never persisted.
        builder.Ignore(menu => menu.DomainEvents);
    }

    private static MenuStatus ParseMenuStatus(string name) => name switch
    {
        "DRAFT" => MenuStatus.Draft,
        "ACTIVE" => MenuStatus.Active,
        "ARCHIVED" => MenuStatus.Archived,
        _ => throw new InvalidOperationException($"Unknown menu status '{name}'.")
    };

    private static CourseType ParseCourseType(string name) => name switch
    {
        "STARTER" => CourseType.Starter,
        "MAIN" => CourseType.Main,
        "DESSERT" => CourseType.Dessert,
        "BEVERAGE" => CourseType.Beverage,
        "OTHER" => CourseType.Other,
        _ => throw new InvalidOperationException($"Unknown course type '{name}'.")
    };

    private static SpiceLevel ParseSpiceLevel(string name) => name switch
    {
        "NONE" => SpiceLevel.None,
        "MILD" => SpiceLevel.Mild,
        "MEDIUM" => SpiceLevel.Medium,
        "HOT" => SpiceLevel.Hot,
        _ => throw new InvalidOperationException($"Unknown spice level '{name}'.")
    };

    private static DietaryTag ParseDietaryTag(string name) => name switch
    {
        "VEGETARIAN" => DietaryTag.Vegetarian,
        "VEGAN" => DietaryTag.Vegan,
        "NON_VEGETARIAN" => DietaryTag.NonVegetarian,
        "HALAL" => DietaryTag.Halal,
        "JAIN" => DietaryTag.Jain,
        "GLUTEN_FREE" => DietaryTag.GlutenFree,
        "DAIRY_FREE" => DietaryTag.DairyFree,
        "NUT_FREE" => DietaryTag.NutFree,
        _ => throw new InvalidOperationException($"Unknown dietary tag '{name}'.")
    };

    private static Allergen ParseAllergen(string name) => name switch
    {
        "GLUTEN" => Allergen.Gluten,
        "DAIRY" => Allergen.Dairy,
        "NUTS" => Allergen.Nuts,
        "PEANUTS" => Allergen.Peanuts,
        "EGGS" => Allergen.Eggs,
        "SOY" => Allergen.Soy,
        "FISH" => Allergen.Fish,
        "SHELLFISH" => Allergen.Shellfish,
        "SESAME" => Allergen.Sesame,
        "MUSTARD" => Allergen.Mustard,
        _ => throw new InvalidOperationException($"Unknown allergen '{name}'.")
    };
}

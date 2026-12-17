using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Entities;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Models;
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
            .HasConversion(id => id.Value, value => MenuId.Rehydrate(value));

        builder.Property(menu => menu.HostId)
            .HasColumnName("HostId")
            .IsRequired()
            .HasConversion(id => id.Value, value => HostId.Rehydrate(value));

        builder.HasIndex(menu => new { menu.HostId, menu.Status })
            .HasDatabaseName("IX_Menus_HostId_Status");

        builder.Property(menu => menu.Title)
            .HasColumnName("Title")
            .HasMaxLength(MenuTitle.MaxLength)
            .IsRequired()
            .HasConversion(title => title.Value, value => MenuTitle.Rehydrate(value));

        builder.Property(menu => menu.Description)
            .HasColumnName("Description")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(menu => menu.Cuisine)
            .HasColumnName("Cuisine")
            .HasMaxLength(200)
            .IsRequired()
            .HasConversion(cuisine => cuisine.Value, value => Cuisine.Rehydrate(value));

        builder.Property(menu => menu.Status)
            .HasColumnName("Status")
            .HasMaxLength(20)
            .IsRequired()
            .HasConversion(status => status.Name, name => Enumeration.Rehydrate<MenuStatus>(name));

        builder.Property(menu => menu.ClonedFrom)
            .HasColumnName("ClonedFrom")
            .HasConversion<Guid?>(
                id => id == null ? null : id.Value,
                value => value == null ? null : MenuId.Rehydrate(value.Value));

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
                .HasConversion(id => id.Value, value => MenuSectionId.Rehydrate(value));

            sections.Property(section => section.Name)
                .HasColumnName("Name")
                .HasMaxLength(200)
                .IsRequired();

            sections.Property(section => section.CourseType)
                .HasColumnName("CourseType")
                .HasMaxLength(20)
                .IsRequired()
                .HasConversion(type => type.Name, name => Enumeration.Rehydrate<CourseType>(name));

            sections.Property(section => section.Description)
                .HasColumnName("Description")
                .HasColumnType("text");

            sections.Property(section => section.DisplayOrder)
                .HasColumnName("DisplayOrder")
                .IsRequired()
                .HasConversion(order => order.Value, value => DisplayOrder.Rehydrate(value));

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
                    .HasConversion(id => id.Value, value => MenuItemId.Rehydrate(value));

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
                    .HasConversion(order => order.Value, value => DisplayOrder.Rehydrate(value));

                items.Property(item => item.DietaryTags)
                    .HasColumnName("DietaryTags")
                    .IsRequired()
                    .HasConversion(
                        tags => tags.Select(tag => tag.Name).ToArray(),
                        names => names.Select(name => Enumeration.Rehydrate<DietaryTag>(name)).ToArray())
                    .Metadata.SetValueComparer(CollectionComparers.For<DietaryTag>());

                items.Property(item => item.Allergens)
                    .HasColumnName("Allergens")
                    .IsRequired()
                    .HasConversion(
                        allergens => allergens.Select(allergen => allergen.Name).ToArray(),
                        names => names.Select(name => Enumeration.Rehydrate<Allergen>(name)).ToArray())
                    .Metadata.SetValueComparer(CollectionComparers.For<Allergen>());

                items.Property(item => item.SpiceLevel)
                    .HasColumnName("SpiceLevel")
                    .HasMaxLength(20)
                    .IsRequired()
                    .HasConversion(level => level.Name, name => Enumeration.Rehydrate<SpiceLevel>(name));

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





}

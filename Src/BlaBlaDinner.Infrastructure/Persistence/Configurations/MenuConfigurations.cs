// using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
// using BlaBlaDinner.Domain.MenuAggregate;
// using BlaBlaDinner.Domain.MenuAggregate.Entities;
// using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.EntityFrameworkCore.Metadata.Builders;
//
// namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;
//
// public class MenuConfigurations : IEntityTypeConfiguration<Menu>
// {
//
//     public void Configure(EntityTypeBuilder<Menu> builder)
//     {
//
//         ConfigureMenusTable(builder);
//
//         ConfigureMenuDinnerIdsTable(builder);
//
//         ConfigureMenuReviewIdsTable(builder);
//
//     }
//
//
//
//     private static void ConfigureMenusTable(EntityTypeBuilder<Menu> builder)
//     {
//         builder.ToTable("Menus");
//         builder.HasKey(m => m.Id);
//
//         //Id
//         builder.Property(m => m.Id)
//             .ValueGeneratedNever()
//             .HasConversion(
//                 id => id.Value,
//                 value => MenuId.Create(value)
//             );
//
//
//         builder.Property(m => m.Name)
//             .HasMaxLength(100);
//
//
//         builder.Property(m => m.Description)
//             .HasMaxLength(100);
//
//
//         builder.OwnsOne(m => m.AverageRating);
//
//
//         builder.Property(m => m.HostId)
//             .HasConversion(
//                 id => id.Value,
//                 value => HostId.Create(value)
//             );
//
//
//         builder.OwnsMany(m => m.Sections, static sb =>
//         {
//             ConfigureMenuSectionsTable(sb);
//         });
//
//         builder.Navigation(m => m.Sections)
//             .HasField("_sections")
//             .UsePropertyAccessMode(PropertyAccessMode.Field);
//
//     }
//
//
//     private static void ConfigureMenuSectionsTable(OwnedNavigationBuilder<Menu, MenuSection> sb)
//     {
//
//         sb.ToTable("MenuSections");
//
//         sb.WithOwner().HasForeignKey("MenuId");
//
//         sb.HasKey("Id", "MenuId");
//
//         sb.Property(ms => ms.Id)
//             .HasColumnName("MenuSectionId")
//             .ValueGeneratedNever()
//             .HasConversion(
//                 id => id.Value,
//                 value => MenuSectionId.Create(value)
//             );
//
//         sb.Property(ms => ms.Name)
//             .HasMaxLength(100);
//
//         sb.Property(ms => ms.Description)
//             .HasMaxLength(100);
//
//         sb.OwnsMany(s => s.MenuItems, static itemBuilder =>
//         {
//             ConfigureMenuSectionItemsTable(itemBuilder);
//         });
//
//
//
//         sb.Navigation(s => s.MenuItems)
//             .HasField("_menuItems")
//             .UsePropertyAccessMode(PropertyAccessMode.Field);
//
//
//     }
//
//
//     private static void ConfigureMenuSectionItemsTable(OwnedNavigationBuilder<MenuSection, MenuItem> itemBuilder)
//     {
//         itemBuilder.ToTable("MenuItems");
//
//         itemBuilder.WithOwner().HasForeignKey("MenuSectionId", "MenuId");
//
//         itemBuilder.HasKey(nameof(MenuItem.Id), "MenuSectionId", "MenuId");
//
//         itemBuilder.Property(i => i.Id)
//             .HasColumnName("MenuItemId")
//             .ValueGeneratedNever()
//             .HasConversion(
//                 id => id.Value,
//                 value => MenuItemId.Create(value));
//
//         itemBuilder.Property(i => i.Name)
//             .HasMaxLength(100);
//
//         itemBuilder.Property(i => i.Description)
//             .HasMaxLength(100);
//
//
//
//     }
//
//
//     private static void ConfigureMenuDinnerIdsTable(EntityTypeBuilder<Menu> builder)
//     {
//         builder.OwnsMany(m => m.DinnerIds, dib =>
//         {
//             dib.ToTable("MenuDinnerIds");
//
//             dib.WithOwner().HasForeignKey("MenuId");
//
//             dib.HasKey("Id");
//
//             dib.Property(d => d.Value)
//                 .HasColumnName("DinnerId")
//                 .ValueGeneratedNever();
//
//         });
//
//         builder.Navigation(s => s.DinnerIds)
//                 .HasField("_dinnerIds")
//                 .UsePropertyAccessMode(PropertyAccessMode.Field);
//
//     }
//
//
//     private static void ConfigureMenuReviewIdsTable(EntityTypeBuilder<Menu> builder)
//     {
//         builder.OwnsMany(m => m.MenuReviewIds, dib =>
//         {
//             dib.ToTable("MenuReviewIds");
//
//             dib.WithOwner().HasForeignKey("MenuId");
//
//             dib.HasKey("Id");
//
//             dib.Property(d => d.Value)
//                 .HasColumnName("ReviewId")
//                 .ValueGeneratedNever();
//
//         });
//
//
//         builder.Navigation(s => s.MenuReviewIds)
//                 .HasField("_menuReviewIds")
//                 .UsePropertyAccessMode(PropertyAccessMode.Field);
//
//
//     }
//
// }

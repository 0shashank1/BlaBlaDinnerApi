// using BlaBlaDinner.Domain.Common.ValueObjects;
// using BlaBlaDinner.Domain.HostAggregate;
// using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
// using BlaBlaDinner.Domain.UserAggregate;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.EntityFrameworkCore.Metadata.Builders;
//
// namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;
//
// public class HostConfiguration : IEntityTypeConfiguration<Host>
// {
//     public void Configure(EntityTypeBuilder<Host> builder)
//     {
//
//         ConfigureHostsTable(builder);
//
//         ConfigureHostMenuIdsTable(builder);
//
//         ConfigureHostDinnerIdsTable(builder);
//     }
//
//         private static void ConfigureHostDinnerIdsTable(EntityTypeBuilder<Host> builder)
//         {
//             builder.OwnsMany(h => h.DinnerIds, dib =>
//             {
//                 dib.ToTable("HostDinnerIds");
//
//                 dib.WithOwner().HasForeignKey("HostId");
//
//                 dib.HasKey("Id");
//
//                 dib.Property(d => d.Value)
//                     .HasColumnName("DinnerId")
//                     .ValueGeneratedNever();
//             });
//
//             builder.Navigation(h => h.DinnerIds)
//                 .HasField("_dinnerIds")
//                 .UsePropertyAccessMode(PropertyAccessMode.Field);
//         }
//
//        private static void ConfigureHostMenuIdsTable(EntityTypeBuilder<Host> builder)
//        {
//            builder.OwnsMany(h => h.MenuIds, mid =>
//            {
//                mid.ToTable("HostMenuIds");
//
//                mid.WithOwner().HasForeignKey("HostId");
//
//                mid.HasKey("Id");
//
//                mid.Property(m => m.Value)
//                    .HasColumnName("MenuId")
//                    .ValueGeneratedNever();
//            });
//
//            builder.Navigation(h => h.MenuIds)
//                .HasField("_menuIds")
//                .UsePropertyAccessMode(PropertyAccessMode.Field);
//        }
//
//     private static void ConfigureHostsTable(EntityTypeBuilder<Host> builder)
//     {
//         builder.ToTable("Hosts");
//
//         builder.HasKey(h => h.Id);
//
//         builder.Property(h => h.Id)
//             .ValueGeneratedNever()
//             .HasConversion(
//             id => id.Value,
//             value => HostId.Create(value));
//
//         builder.Property(h => h.FirstName)
//             .HasMaxLength(100);
//
//         builder.Property(h => h.LastName)
//             .HasMaxLength(100);
//
//         builder.Property(h => h.ProfileImage)
//             .HasMaxLength(2000)
//             .HasConversion(
//                 url => url.Value,
//                 value => Url.Create(value));
//
//         builder.OwnsOne(h => h.AverageRating);
//
//         builder.Property(h => h.UserId)
//             .HasConversion(
//                 id => id.Value,
//                 value => UserId.Create(value));
//
//     }
// }

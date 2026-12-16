// using BlaBlaDinner.Domain.Common.ValueObjects;
// using BlaBlaDinner.Domain.GuestAggregate;
// using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
// using BlaBlaDinner.Domain.UserAggregate;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.EntityFrameworkCore.Metadata.Builders;
//
// namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;
//
// public class GuestConfiguration : IEntityTypeConfiguration<Guest>
// {
//     public void Configure(EntityTypeBuilder<Guest> builder)
//     {
//         ConfigureGuestsTable(builder);
//
//         ConfigureGuestDinnerIdsTable(builder);
//
//         ConfigureGuestBillIdsTable(builder);
//         ConfigureGuestMenuReviewIdsTable(builder);
//         ConfigureGuestRatingIdsTable(builder);
//     }
//
//     private static void ConfigureGuestsTable(EntityTypeBuilder<Guest> builder)
//     {
//         builder.ToTable("Guests");
//         builder.HasKey(g => g.Id);
//
//         builder.Property(g => g.Id)
//             .ValueGeneratedNever()
//             .HasConversion(
//                 id => id.Value,
//                 value => GuestId.Create(value));
//
//         builder.Property(g => g.FirstName)
//             .HasMaxLength(100);
//
//         builder.Property(g => g.LastName)
//             .HasMaxLength(100);
//
//         builder.Property(g => g.ProfileImage)
//             .HasMaxLength(2000)
//             .HasConversion(
//                 url => url.Value,
//                 value => Url.Create(value));
//
//         builder.OwnsOne(g => g.AverageRating);
//
//         builder.Property(g => g.UserId)
//             .HasConversion(
//                 id => id.Value,
//                 value => UserId.Create(value));
//     }
//
//     private static void ConfigureGuestDinnerIdsTable(EntityTypeBuilder<Guest> builder)
//     {
//         builder.OwnsMany(g => g.DinnerIds, dib =>
//         {
//             dib.ToTable("GuestDinnerIds");
//
//             dib.WithOwner().HasForeignKey("GuestId");
//
//             dib.HasKey("Id");
//
//             dib.Property(d => d.Value)
//                 .HasColumnName("DinnerId")
//                 .ValueGeneratedNever();
//         });
//
//         builder.Navigation(g => g.DinnerIds)
//             .HasField("_dinnerIds")
//             .UsePropertyAccessMode(PropertyAccessMode.Field);
//     }
//
//
//     private static void ConfigureGuestBillIdsTable(EntityTypeBuilder<Guest> builder)
//     {
//         builder.OwnsMany(g => g.BillIds, bib =>
//         {
//             bib.ToTable("GuestBillIds");
//
//             bib.WithOwner().HasForeignKey("GuestId");
//
//             bib.HasKey("Id");
//
//             bib.Property(b => b.Value)
//                 .HasColumnName("BillId")
//                 .ValueGeneratedNever();
//         });
//
//         builder.Navigation(g => g.BillIds)
//             .HasField("_billIds")
//             .UsePropertyAccessMode(PropertyAccessMode.Field);
//     }
//
//     private static void ConfigureGuestMenuReviewIdsTable(EntityTypeBuilder<Guest> builder)
//     {
//         builder.OwnsMany(g => g.MenuReviewIds, mrb =>
//         {
//             mrb.ToTable("GuestMenuReviewIds");
//
//             mrb.WithOwner().HasForeignKey("GuestId");
//
//             mrb.HasKey("Id");
//
//             mrb.Property(r => r.Value)
//                 .HasColumnName("MenuReviewId")
//                 .ValueGeneratedNever();
//         });
//
//         builder.Navigation(g => g.MenuReviewIds)
//             .HasField("_menuReviewIds")
//             .UsePropertyAccessMode(PropertyAccessMode.Field);
//     }
//
//     private static void ConfigureGuestRatingIdsTable(EntityTypeBuilder<Guest> builder)
//     {
//         builder.OwnsMany(g => g.GuestRatingIds, grb =>
//         {
//             grb.ToTable("GuestRatingIds");
//
//             grb.WithOwner().HasForeignKey("GuestId");
//
//             grb.HasKey("Id");
//
//             grb.Property(r => r.Value)
//                 .HasColumnName("GuestRatingId")
//                 .ValueGeneratedNever();
//         });
//
//         builder.Navigation(g => g.GuestRatingIds)
//             .HasField("_guestRatingIds")
//             .UsePropertyAccessMode(PropertyAccessMode.Field);
//     }
// }

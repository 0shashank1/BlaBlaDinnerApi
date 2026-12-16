// using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
// using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
// using BlaBlaDinner.Domain.GuestRatingAggregate;
// using BlaBlaDinner.Domain.GuestRatingAggregate.ValueObjects;
// using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.EntityFrameworkCore.Metadata.Builders;
//
// namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;
//
// public class GuestRatingConfiguration : IEntityTypeConfiguration<GuestRating>
// {
//     public void Configure(EntityTypeBuilder<GuestRating> builder)
//     {
//         ConfigureGuestRatingsTable(builder);
//     }
//
//     private static void ConfigureGuestRatingsTable(EntityTypeBuilder<GuestRating> builder)
//     {
//         builder.ToTable("GuestRatings");
//         builder.HasKey(r => r.Id);
//
//         builder.Property(r => r.Id)
//             .ValueGeneratedNever()
//             .HasConversion(
//                 id => id.Value,
//                 value => GuestRatingId.Create(value));
//
//         builder.Property(r => r.HostId)
//             .HasConversion(
//                 id => id.Value,
//                 value => HostId.Create(value));
//
//         builder.Property(r => r.GuestId)
//             .HasConversion(
//                 id => id.Value,
//                 value => GuestId.Create(value));
//
//         builder.Property(r => r.DinnerId)
//             .HasConversion(
//                 id => id.Value,
//                 value => DinnerId.Create(value));
//
//         builder.OwnsOne(r => r.Rating, rb =>
//         {
//             rb.Property(rating => rating.Value)
//                 .HasColumnName("Rating");
//         });
//     }
// }

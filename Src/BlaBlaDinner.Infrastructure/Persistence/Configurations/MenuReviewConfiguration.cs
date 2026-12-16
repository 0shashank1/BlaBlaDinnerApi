// using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
// using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
// using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
// using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;
// using BlaBlaDinner.Domain.MenuReviewAggregate;
// using BlaBlaDinner.Domain.MenuReviewAggregate.ValueObjects;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.EntityFrameworkCore.Metadata.Builders;
//
// namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;
//
// public class MenuReviewConfigurations : IEntityTypeConfiguration<MenuReview>
// {
//     public void Configure(EntityTypeBuilder<MenuReview> builder)
//     {
//         ConfigureMenuReviewsTable(builder);
//     }
//
//     private static void ConfigureMenuReviewsTable(EntityTypeBuilder<MenuReview> builder)
//     {
//         builder.ToTable("MenuReviews");
//         builder.HasKey(r => r.Id);
//
//         builder.Property(r => r.Id)
//             .ValueGeneratedNever()
//             .HasConversion(
//                 id => id.Value,
//                 value => MenuReviewId.Create(value));
//
//         builder.OwnsOne(r => r.Rating, rb =>
//         {
//             rb.Property(rating => rating.Value)
//                 .HasColumnName("Rating");
//         });
//
//         builder.Property(r => r.Comment)
//             .HasMaxLength(1000)
//             .HasConversion(
//                 comment => comment.Value,
//                 value => Comment.Create(value));
//
//         builder.Property(r => r.HostId)
//             .HasConversion(
//                 id => id.Value,
//                 value => HostId.Create(value));
//
//         builder.Property(r => r.MenuId)
//             .HasConversion(
//                 id => id.Value,
//                 value => MenuId.Create(value));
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
//     }
// }

// using BlaBlaDinner.Domain.BillAggregate;
// using BlaBlaDinner.Domain.BillAggregate.ValueObjects;
// using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
// using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
// using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.EntityFrameworkCore.Metadata.Builders;
//
// namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;
//
// public class BillConfiguration : IEntityTypeConfiguration<Bill>
// {
//     public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Bill> builder)
//     {
//         ConfigureBillsTable(builder);
//     }
//
//     private static void ConfigureBillsTable(EntityTypeBuilder<Bill> builder)
//     {
//         builder.ToTable("Bills");
//
//         builder.HasKey(b => b.Id);
//
//         builder.Property(b => b.Id)
//             .ValueGeneratedNever()
//             .HasConversion(
//                 id => id.Value,
//                 value => BillId.Create(value));
//
//         builder.Property(b => b.DinnerId)
//             .ValueGeneratedNever()
//             .HasConversion(
//             id => id.Value,
//             value => DinnerId.Create(value));
//
//         builder.Property(b => b.GuestId)
//             .ValueGeneratedNever()
//             .HasConversion(
//             id => id.Value,
//             value => GuestId.Create(value));
//
//         builder.Property(b => b.HostId)
//             .ValueGeneratedNever()
//             .HasConversion(
//             id => id.Value,
//             value => HostId.Create(value));
//
//
//         builder.OwnsOne(b => b.Price, pb =>
//         {
//             pb.Property(p => p.Value)
//                 .HasColumnName("Price");
//
//             pb.Property(p => p.Currency)
//                 .HasColumnName("Currency")
//                 .HasMaxLength(3);
//         });
//
//     }
// }

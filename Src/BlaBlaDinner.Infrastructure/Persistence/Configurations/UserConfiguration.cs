// using BlaBlaDinner.Domain.UserAggregate;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.EntityFrameworkCore.Metadata.Builders;
//
// namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;
//
// public class UserConfiguration : IEntityTypeConfiguration<User>
// {
//     public void Configure(EntityTypeBuilder<User> builder)
//     {
//         builder.ToTable("Users");
//
//         builder.HasKey(u => u.Id);
//
//         builder.Property(u => u.Id)
//             .ValueGeneratedNever()
//             .HasConversion(
//                 id => id.Value,
//                 value => UserId.Create(value));
//
//         builder.Property(u => u.FirstName)
//             .HasMaxLength(100);
//
//         builder.Property(u => u.LastName)
//             .HasMaxLength(100);
//
//         builder.Property(u => u.Email)
//             .HasMaxLength(200);
//
//         builder.Property(u => u.Password)
//             .HasMaxLength(200);
//
//         builder.HasIndex(u => u.Email)
//             .IsUnique();
//     }
// }

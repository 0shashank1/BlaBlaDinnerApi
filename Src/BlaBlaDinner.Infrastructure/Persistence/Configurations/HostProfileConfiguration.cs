using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for the HostProfile aggregate (I-PRF-H1..H5). There are no child entities:
/// home base, verification and the rating snapshot are owned value objects flattened into the
/// root row, while the two string collections are stored as Postgres arrays. The rating snapshot
/// is a read-only replica of RatingSummaryUpdated and is never written by this context.
/// </summary>
public sealed class HostProfileConfiguration : IEntityTypeConfiguration<HostProfile>
{
    public void Configure(EntityTypeBuilder<HostProfile> builder)
    {
        builder.ToTable("HostProfiles");

        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id)
            .ValueGeneratedNever()
            .HasConversion(id => id.Value, value => HostId.Create(value));

        // hostId == userId (I-PRF-H1): a UNIQUE index guarantees one profile per account.
        builder.Property(profile => profile.UserId)
            .HasColumnName("UserId")
            .IsRequired();

        builder.HasIndex(profile => profile.UserId)
            .HasDatabaseName("UX_HostProfiles_UserId")
            .IsUnique();

        builder.HasIndex(profile => profile.Status)
            .HasDatabaseName("IX_HostProfiles_Status");

        builder.Property(profile => profile.DisplayName)
            .HasColumnName("DisplayName")
            .HasMaxLength(DisplayName.MaxLength)
            .IsRequired()
            .HasConversion(name => name.Value, value => DisplayName.Create(value));

        builder.Property(profile => profile.Bio)
            .HasColumnName("Bio")
            .HasMaxLength(Bio.MaxLength)
            .IsRequired()
            .HasConversion(bio => bio.Value, value => Bio.Create(value));

        // PhotoUrl wraps a nullable string: convertsNulls keeps null as "no photo" instead of
        // materialising a null VO reference, which the aggregate never allows.
#pragma warning disable EF1001 // ValueConverter null-conversion ctor is EF-internal but public fluent overloads cannot express it.
        builder.Property(profile => profile.PhotoUrl)
            .HasColumnName("PhotoUrl")
            .HasMaxLength(2048)
            .IsRequired(false)
            .HasConversion(new ValueConverter<PhotoUrl, string?>(
                url => url.Value,
                value => PhotoUrl.Create(value),
                convertsNulls: true));
#pragma warning restore EF1001

        builder.OwnsOne(profile => profile.HomeBase, homeBase =>
        {
            homeBase.Property(value => value.City)
                .HasColumnName("HomeBaseCity")
                .HasMaxLength(200)
                .IsRequired();
            homeBase.Property(value => value.Region)
                .HasColumnName("HomeBaseRegion")
                .HasMaxLength(200);
            homeBase.Property(value => value.CountryCode)
                .HasColumnName("HomeBaseCountryCode")
                .HasMaxLength(2)
                .IsRequired();
        });
        builder.Navigation(profile => profile.HomeBase).IsRequired();

        builder.OwnsOne(profile => profile.Verification, verification =>
        {
            verification.Property(value => value.Status)
                .HasColumnName("VerificationStatus")
                .HasMaxLength(20)
                .IsRequired()
                .HasConversion(
                    status => status.Name,
                    name => ParseVerificationStatus(name));
            verification.Property(value => value.VerifiedAtUtc)
                .HasColumnName("VerifiedAtUtc");
            verification.Property(value => value.VerifiedBy)
                .HasColumnName("VerifiedBy");
        });
        builder.Navigation(profile => profile.Verification).IsRequired();

        builder.OwnsOne(profile => profile.RatingSnapshot, rating =>
        {
            rating.Property(value => value.Average)
                .HasColumnName("RatingAverage")
                .HasPrecision(3, 2)
                .IsRequired();
            rating.Property(value => value.Count)
                .HasColumnName("RatingCount")
                .IsRequired();
        });
        builder.Navigation(profile => profile.RatingSnapshot).IsRequired();

        builder.Property(profile => profile.Status)
            .HasColumnName("Status")
            .HasMaxLength(20)
            .IsRequired()
            .HasConversion(
                status => status.Name,
                name => ParseProfileStatus(name));

        builder.Property(profile => profile.Languages)
            .HasColumnName("Languages")
            .IsRequired()
            .HasField("_languages")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(
                languages => languages.Select(language => language.Value).ToArray(),
                values => values.Select(ParseLanguageCode).ToArray());

        builder.Property(profile => profile.CuisineSpecialties)
            .HasColumnName("CuisineSpecialties")
            .IsRequired()
            .HasField("_cuisineSpecialties")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(
                tags => tags.Select(tag => tag.Value).ToArray(),
                values => values.Select(ParseCuisineTag).ToArray());

        // Optimistic concurrency for SaveAsync(profile, expectedVersion).
        builder.Property(profile => profile.Version)
            .HasColumnName("Version")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(profile => profile.CreatedAtUtc)
            .HasColumnName("CreatedAtUtc")
            .IsRequired();
        builder.Property(profile => profile.UpdatedAtUtc)
            .HasColumnName("UpdatedAtUtc")
            .IsRequired();

        // In-memory only; never persisted.
        builder.Ignore(profile => profile.DomainEvents);
    }

    private static ProfileStatus ParseProfileStatus(string name) => name switch
    {
        "ACTIVE" => ProfileStatus.Active,
        _ => throw new InvalidOperationException($"Unknown profile status '{name}'.")
    };

    private static VerificationStatus ParseVerificationStatus(string name) => name switch
    {
        "UNVERIFIED" => VerificationStatus.Unverified,
        "VERIFIED" => VerificationStatus.Verified,
        "REVOKED" => VerificationStatus.Revoked,
        _ => throw new InvalidOperationException($"Unknown verification status '{name}'.")
    };

    private static LanguageCode ParseLanguageCode(string value) => LanguageCode.Create(value);

    private static CuisineTag ParseCuisineTag(string value) => CuisineTag.Create(value);
}

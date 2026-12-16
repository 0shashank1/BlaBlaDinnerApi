using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for the GuestProfile aggregate (I-PRF-G1..G5). Home base, reliability and the
/// rating snapshot are owned value objects flattened into the root row; dietary preferences and
/// allergies are Postgres arrays. The processed booking ids live in a technical inbox table so
/// idempotency survives rehydration (I-PRF-G3). Domain events are never persisted.
/// </summary>
public sealed class GuestProfileConfiguration : IEntityTypeConfiguration<GuestProfile>
{
    public void Configure(EntityTypeBuilder<GuestProfile> builder)
    {
        builder.ToTable("GuestProfiles");

        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id)
            .ValueGeneratedNever()
            .HasConversion(id => id.Value, value => GuestId.Create(value));

        // guestId == userId (I-PRF-G1): one profile per account.
        builder.Property(profile => profile.UserId)
            .HasColumnName("UserId")
            .IsRequired();

        builder.HasIndex(profile => profile.UserId)
            .HasDatabaseName("UX_GuestProfiles_UserId")
            .IsUnique();

        builder.HasIndex(profile => profile.Status)
            .HasDatabaseName("IX_GuestProfiles_Status");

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

        builder.OwnsOne(profile => profile.Reliability, reliability =>
        {
            reliability.Property(value => value.CompletedBookings)
                .HasColumnName("CompletedBookings")
                .IsRequired();
            reliability.Property(value => value.LateCancellations)
                .HasColumnName("LateCancellations")
                .IsRequired();
            reliability.Property(value => value.NoShows)
                .HasColumnName("NoShows")
                .IsRequired();
        });
        builder.Navigation(profile => profile.Reliability).IsRequired();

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

        builder.Property(profile => profile.DietaryPreferences)
            .HasColumnName("DietaryPreferences")
            .IsRequired()
            .HasField("_dietaryPreferences")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(
                tags => tags.Select(tag => tag.Name).ToArray(),
                names => names.Select(ParseDietaryTag).ToArray());

        builder.Property(profile => profile.Allergies)
            .HasColumnName("Allergies")
            .IsRequired()
            .HasField("_allergies")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(
                allergens => allergens.Select(allergen => allergen.Name).ToArray(),
                names => names.Select(ParseAllergen).ToArray());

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

        // Idempotency state is stored in GuestProfileReliabilityInbox, not in the root row.
        builder.Ignore(profile => profile.ProcessedReliabilityBookingIds);

        // In-memory only; never persisted.
        builder.Ignore(profile => profile.DomainEvents);
    }

    private static ProfileStatus ParseProfileStatus(string name) => name switch
    {
        "ACTIVE" => ProfileStatus.Active,
        _ => throw new InvalidOperationException($"Unknown profile status '{name}'.")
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

/// <summary>
/// Technical inbox row backing GuestProfile.ProcessedReliabilityBookingIds (I-PRF-G3). It is
/// written by the Profiles repository when applying at-least-once booking reliability events.
/// </summary>
public sealed class GuestProfileReliabilityInboxEntry
{
    public GuestId GuestId { get; set; } = default!;
    public Guid BookingId { get; set; }
    public DateTime ProcessedAtUtc { get; set; }
}

/// <summary>
/// Maps the idempotency inbox. The composite key makes a repeated delivery of the same booking
/// event a no-op even after the profile has been rehydrated.
/// </summary>
public sealed class GuestProfileReliabilityInboxConfiguration
    : IEntityTypeConfiguration<GuestProfileReliabilityInboxEntry>
{
    public void Configure(EntityTypeBuilder<GuestProfileReliabilityInboxEntry> builder)
    {
        builder.ToTable("GuestProfileReliabilityInbox");

        builder.HasKey(entry => new { entry.GuestId, entry.BookingId });
        builder.Property(entry => entry.GuestId)
            .HasColumnName("GuestId")
            .IsRequired()
            .HasConversion(id => id.Value, value => GuestId.Create(value));
        builder.Property(entry => entry.BookingId)
            .HasColumnName("BookingId")
            .IsRequired();
        builder.Property(entry => entry.ProcessedAtUtc)
            .HasColumnName("ProcessedAtUtc")
            .IsRequired();

        builder.HasOne<GuestProfile>()
            .WithMany()
            .HasForeignKey(entry => entry.GuestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

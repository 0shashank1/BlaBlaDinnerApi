using System.Text.Json;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Entities;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using BookingPolicyVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.BookingPolicy;
using CancellationPolicyVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.CancellationPolicy;
using PricingVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.Pricing;
using VenueVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.Venue;

namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for the Dinner aggregate (I-DIN-1..10). The root row flattens its value
/// objects into named scalar columns; the immutable MenuSnapshot is a local replica stored as
/// jsonb. SeatAllocation is an owned inventory record, not a Booking. Derived availability
/// fields and domain events are never persisted.
/// </summary>
public sealed class DinnerConfiguration : IEntityTypeConfiguration<Dinner>
{
    private static readonly JsonSerializerOptions SnapshotJsonOptions =
        new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<Dinner> builder)
    {
        builder.ToTable("Dinners");

        builder.HasKey(dinner => dinner.Id);
        builder.Property(dinner => dinner.Id)
            .ValueGeneratedNever()
            .HasConversion(id => id.Value, value => DinnerId.Create(value));

        builder.Property(dinner => dinner.HostId)
            .HasColumnName("HostId")
            .IsRequired()
            .HasConversion(id => id.Value, value => HostId.Create(value));

        builder.Property(dinner => dinner.Status)
            .HasColumnName("Status")
            .HasMaxLength(20)
            .IsRequired()
            .HasConversion(status => status.Name, name => ParseDinnerStatus(name));

        builder.HasIndex(dinner => dinner.Status)
            .HasDatabaseName("IX_Dinners_Status");

        builder.Property(dinner => dinner.Title)
            .HasColumnName("Title")
            .HasMaxLength(200)
            .IsRequired()
            .HasConversion(title => title.Value, value => DinnerTitle.Create(value));

        builder.Property(dinner => dinner.Description)
            .HasColumnName("Description")
            .HasMaxLength(2000)
            .IsRequired()
            .HasConversion(
                description => description.Value,
                value => DinnerDescription.Create(value));

        builder.OwnsOne(dinner => dinner.MenuRef, menuRef =>
        {
            menuRef.Property(value => value.MenuId)
                .HasColumnName("MenuRefMenuId")
                .IsRequired();
            menuRef.Property(value => value.MenuVersion)
                .HasColumnName("MenuRefMenuVersion")
                .IsRequired();
        });
        builder.Navigation(dinner => dinner.MenuRef).IsRequired();

        // Immutable published-language replica. A DTO is used because the domain records expose
        // IReadOnlyList/IEnumerable constructor parameters that System.Text.Json cannot bind.
#pragma warning disable EF1001 // ValueConverter null-conversion ctor is EF-internal but public fluent overloads cannot express it.
        builder.Property(dinner => dinner.MenuSnapshot)
            .HasColumnName("MenuSnapshot")
            .HasColumnType("jsonb")
            .IsRequired(false)
            .HasConversion(new ValueConverter<MenuSnapshot?, string?>(
                snapshot => JsonSerializer.Serialize(ToSnapshotDto(snapshot!), SnapshotJsonOptions),
                json => json == null ? null : FromSnapshotDto(
                    JsonSerializer.Deserialize<SnapshotDto>(json, SnapshotJsonOptions)!),
                convertsNulls: true));
#pragma warning restore EF1001

        // All of these value objects are null while a dinner is still a draft. Their invariants
        // are enforced by the aggregate, so the columns are nullable by design.
        builder.OwnsOne(dinner => dinner.Schedule, schedule =>
        {
            schedule.Property(value => value.StartAtUtc)
                .HasColumnName("ScheduleStartAtUtc")
                .HasColumnType("timestamp with time zone");
            schedule.HasIndex(value => value.StartAtUtc)
                .HasDatabaseName("IX_Dinners_ScheduleStartAtUtc");
            schedule.Property(value => value.EndAtUtc)
                .HasColumnName("ScheduleEndAtUtc")
                .HasColumnType("timestamp with time zone");
            schedule.Property(value => value.TimeZone)
                .HasColumnName("ScheduleTimeZone")
                .HasMaxLength(64);
            schedule.Property(value => value.BookingClosesAtUtc)
                .HasColumnName("ScheduleBookingClosesAtUtc")
                .HasColumnType("timestamp with time zone");
            schedule.HasIndex(value => value.BookingClosesAtUtc)
                .HasDatabaseName("IX_Dinners_ScheduleBookingClosesAtUtc");
        });

        builder.ComplexProperty(dinner => dinner.Venue!, venue =>
        {
            venue.ComplexProperty(value => value.Address, address =>
            {
                address.Property(value => value.Line1)
                    .HasColumnName("VenueAddressLine1")
                    .HasMaxLength(300);
                address.Property(value => value.Line2)
                    .HasColumnName("VenueAddressLine2")
                    .HasMaxLength(300);
                address.Property(value => value.Locality)
                    .HasColumnName("VenueAddressLocality")
                    .HasMaxLength(200);
                address.Property(value => value.City)
                    .HasColumnName("VenueAddressCity")
                    .HasMaxLength(200);
                address.Property(value => value.Region)
                    .HasColumnName("VenueAddressRegion")
                    .HasMaxLength(200);
                address.Property(value => value.PostalCode)
                    .HasColumnName("VenueAddressPostalCode")
                    .HasMaxLength(20);
                address.Property(value => value.CountryCode)
                    .HasColumnName("VenueAddressCountryCode")
                    .HasMaxLength(2);
            });

            venue.ComplexProperty(value => value.Location, location =>
            {
                location.Property(value => value.Latitude)
                    .HasColumnName("VenueLocationLatitude")
                    .HasColumnType("double precision");
                location.Property(value => value.Longitude)
                    .HasColumnName("VenueLocationLongitude")
                    .HasColumnType("double precision");
            });

            venue.ComplexProperty(value => value.PublicArea, publicArea =>
            {
                publicArea.Property(value => value.Locality)
                    .HasColumnName("VenuePublicAreaLocality")
                    .HasMaxLength(200);
                publicArea.Property(value => value.RadiusMeters)
                    .HasColumnName("VenuePublicAreaRadiusMeters");
                publicArea.ComplexProperty(value => value.ApproximatePoint, point =>
                {
                    point.Property(value => value.Latitude)
                        .HasColumnName("VenuePublicAreaApproximateLatitude")
                        .HasColumnType("double precision");
                    point.Property(value => value.Longitude)
                        .HasColumnName("VenuePublicAreaApproximateLongitude")
                        .HasColumnType("double precision");
                });
            });

            venue.Property(value => value.AccessNotes)
                .HasColumnName("VenueAccessNotes")
                .HasColumnType("text");
        });

        builder.OwnsOne(dinner => dinner.Capacity, capacity =>
        {
            capacity.Property(value => value.TotalSlots)
                .HasColumnName("CapacityTotalSlots");
            capacity.Property(value => value.MinSlotsPerBooking)
                .HasColumnName("CapacityMinSlotsPerBooking");
            capacity.Property(value => value.MaxSlotsPerBooking)
                .HasColumnName("CapacityMaxSlotsPerBooking");
        });

        builder.OwnsOne(dinner => dinner.Pricing, pricing =>
        {
            pricing.OwnsOne(value => value.PricePerSlot, price =>
            {
                price.Property(value => value.Amount)
                    .HasColumnName("PricingAmount")
                    .HasColumnType("bigint")
                    .HasConversion(amount => (long)amount, value => (int)value);
                price.Property(value => value.Currency)
                    .HasColumnName("PricingCurrency")
                    .HasMaxLength(3);
            });
            pricing.Property(value => value.PricingVersion)
                .HasColumnName("PricingPricingVersion");
        });

        builder.OwnsOne(dinner => dinner.BookingPolicy, policy =>
        {
            policy.Property(value => value.Mode)
                .HasColumnName("BookingPolicyMode")
                .HasMaxLength(30)
                .HasConversion(mode => mode.Name, name => ParseBookingMode(name));
            policy.Property(value => value.ApprovalTimeoutHours)
                .HasColumnName("BookingPolicyApprovalTimeoutHours");
        });

        builder.OwnsOne(dinner => dinner.CancellationPolicy, policy =>
        {
            policy.Property(value => value.Type)
                .HasColumnName("CancellationPolicyType")
                .HasMaxLength(20)
                .HasConversion(type => type.Name, name => ParseCancellationPolicyType(name));
            policy.Property(value => value.FreeCancellationHoursBeforeStart)
                .HasColumnName("CancellationPolicyFreeCancellationHoursBeforeStart");
        });

        builder.Property(dinner => dinner.HouseRules)
            .HasColumnName("HouseRules")
            .HasColumnType("text[]")
            .IsRequired()
            .HasField("_houseRules")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(rules => rules.ToArray(), values => values.ToArray());

        builder.Property(dinner => dinner.DietaryTags)
            .HasColumnName("DietaryTags")
            .HasColumnType("text[]")
            .IsRequired()
            .HasField("_dietaryTags")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(
                tags => tags.Select(tag => tag.Name).ToArray(),
                names => names.Select(ParseDietaryTag).ToArray());

        builder.Property(dinner => dinner.CuisineTags)
            .HasColumnName("CuisineTags")
            .HasColumnType("text[]")
            .IsRequired()
            .HasField("_cuisineTags")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(
                tags => tags.Select(tag => tag.Value).ToArray(),
                values => values.Select(CuisineTag.Create).ToArray());

        // Optimistic concurrency for SaveAsync(dinner, expectedVersion).
        builder.Property(dinner => dinner.Version)
            .HasColumnName("Version")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(dinner => dinner.CreatedAtUtc)
            .HasColumnName("CreatedAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(dinner => dinner.PublishedAtUtc)
            .HasColumnName("PublishedAtUtc")
            .HasColumnType("timestamp with time zone");
        builder.Property(dinner => dinner.UpdatedAtUtc)
            .HasColumnName("UpdatedAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.OwnsMany(dinner => dinner.Allocations, allocations =>
        {
            allocations.ToTable("DinnerSeatAllocations");
            allocations.WithOwner().HasForeignKey("DinnerId");
            allocations.HasKey(allocation => allocation.Id);

            allocations.Property(allocation => allocation.Id)
                .ValueGeneratedNever()
                .HasConversion(id => id.Value, value => AllocationId.Create(value));

            allocations.Property(allocation => allocation.BookingId)
                .HasColumnName("BookingId")
                .IsRequired()
                .HasConversion(id => id.Value, value => BookingId.Create(value));

            allocations.Property(allocation => allocation.GuestId)
                .HasColumnName("GuestId")
                .IsRequired()
                .HasConversion(id => id.Value, value => GuestId.Create(value));

            allocations.Property(allocation => allocation.Slots)
                .HasColumnName("Slots")
                .IsRequired();

            allocations.Property(allocation => allocation.Status)
                .HasColumnName("Status")
                .HasMaxLength(20)
                .IsRequired()
                .HasConversion(status => status.Name, name => ParseAllocationStatus(name));

            allocations.Property(allocation => allocation.ReservedAtUtc)
                .HasColumnName("ReservedAtUtc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();
            allocations.Property(allocation => allocation.ReleasedAtUtc)
                .HasColumnName("ReleasedAtUtc")
                .HasColumnType("timestamp with time zone");

            allocations.HasIndex("DinnerId")
                .HasDatabaseName("IX_DinnerSeatAllocations_DinnerId");

            // Duplicate saga delivery and double booking are rejected while an allocation is RESERVED.
            allocations.HasIndex("DinnerId", "BookingId")
                .HasDatabaseName("UX_DinnerSeatAllocations_DinnerId_BookingId")
                .IsUnique()
                .HasFilter("\"Status\" = 'RESERVED'");
            allocations.HasIndex("DinnerId", "GuestId")
                .HasDatabaseName("UX_DinnerSeatAllocations_DinnerId_GuestId")
                .IsUnique()
                .HasFilter("\"Status\" = 'RESERVED'");

            // Derived from Status; never stored.
            allocations.Ignore(allocation => allocation.IsReserved);
        });

        builder.Navigation(dinner => dinner.Allocations)
            .HasField("_allocations")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Derived availability is always recomputed from allocations.
        builder.Ignore(dinner => dinner.ReservedSlots);
        builder.Ignore(dinner => dinner.AvailableSlots);
        builder.Ignore(dinner => dinner.IsSoldOut);

        // In-memory only; never persisted.
        builder.Ignore(dinner => dinner.DomainEvents);
    }

    private static DinnerStatus ParseDinnerStatus(string name) => name switch
    {
        "DRAFT" => DinnerStatus.Draft,
        "PUBLISHED" => DinnerStatus.Published,
        "BOOKING_CLOSED" => DinnerStatus.BookingClosed,
        "CANCELLED" => DinnerStatus.Cancelled,
        "COMPLETED" => DinnerStatus.Completed,
        _ => throw new InvalidOperationException($"Unknown dinner status '{name}'.")
    };

    private static AllocationStatus ParseAllocationStatus(string name) => name switch
    {
        "RESERVED" => AllocationStatus.Reserved,
        "RELEASED" => AllocationStatus.Released,
        _ => throw new InvalidOperationException($"Unknown allocation status '{name}'.")
    };

    private static BookingMode ParseBookingMode(string name) => name switch
    {
        "INSTANT" => BookingMode.Instant,
        "REQUIRES_APPROVAL" => BookingMode.RequiresApproval,
        _ => throw new InvalidOperationException($"Unknown booking mode '{name}'.")
    };

    private static CancellationPolicyType ParseCancellationPolicyType(string name) => name switch
    {
        "FLEXIBLE" => CancellationPolicyType.Flexible,
        "MODERATE" => CancellationPolicyType.Moderate,
        "STRICT" => CancellationPolicyType.Strict,
        _ => throw new InvalidOperationException($"Unknown cancellation policy type '{name}'.")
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

    private static SnapshotDto ToSnapshotDto(MenuSnapshot snapshot) => new(
        snapshot.Title,
        snapshot.Cuisine,
        snapshot.SourceMenuId,
        snapshot.SourceVersion,
        snapshot.CapturedAtUtc,
        snapshot.Sections.Select(section => new SectionDto(
            section.Name,
            section.CourseType,
            section.Description,
            section.DisplayOrder,
            section.Items.Select(item => new ItemDto(
                item.Name,
                item.Description,
                item.DisplayOrder,
                item.DietaryTags.ToArray(),
                item.Allergens.ToArray(),
                item.SpiceLevel)).ToArray())).ToArray());

    private static MenuSnapshot FromSnapshotDto(SnapshotDto dto) => new(
        dto.Title,
        dto.Cuisine,
        dto.SourceMenuId,
        dto.SourceVersion,
        dto.CapturedAtUtc,
        dto.Sections.Select(section => new MenuSectionSnapshot(
            section.Name,
            section.CourseType,
            section.Description,
            section.DisplayOrder,
            section.Items.Select(item => new MenuItemSnapshot(
                item.Name,
                item.Description,
                item.DisplayOrder,
                item.DietaryTags,
                item.Allergens,
                item.SpiceLevel)).ToArray())).ToArray());

    private sealed record ItemDto(
        string Name,
        string Description,
        int DisplayOrder,
        IReadOnlyList<string> DietaryTags,
        IReadOnlyList<string> Allergens,
        string SpiceLevel);

    private sealed record SectionDto(
        string Name,
        string CourseType,
        string? Description,
        int DisplayOrder,
        IReadOnlyList<ItemDto> Items);

    private sealed record SnapshotDto(
        string Title,
        string Cuisine,
        Guid SourceMenuId,
        int SourceVersion,
        DateTime CapturedAtUtc,
        IReadOnlyList<SectionDto> Sections);
}

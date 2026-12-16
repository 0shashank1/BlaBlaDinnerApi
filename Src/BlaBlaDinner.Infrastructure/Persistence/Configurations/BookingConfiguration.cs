using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Entities;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using BillLineCodeVo = BlaBlaDinner.Domain.Booking.BookingAggregate.Enums.BillLineCode;
using BookingModeVo = BlaBlaDinner.Domain.Booking.BookingAggregate.Enums.BookingMode;
using CancellationPolicyTypeVo = BlaBlaDinner.Domain.Booking.BookingAggregate.Enums.CancellationPolicyType;

namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for the Booking aggregate (I-BKG-1..9). Snapshotted value objects are flattened
/// into the root row; attendees and the immutable bill live in owned tables behind the root.
/// Domain events and the local DinnerOffer read model are never persisted here.
/// </summary>
public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");

        builder.HasKey(booking => booking.Id);
        builder.Property(booking => booking.Id)
            .ValueGeneratedNever()
            .HasConversion(id => id.Value, value => BookingId.Rehydrate(value));

        builder.Property(booking => booking.DinnerId)
            .HasColumnName("DinnerId")
            .IsRequired()
            .HasConversion(id => id.Value, value => DinnerId.Rehydrate(value));
        builder.Property(booking => booking.HostId)
            .HasColumnName("HostId")
            .IsRequired()
            .HasConversion(id => id.Value, value => HostId.Rehydrate(value));
        builder.Property(booking => booking.GuestId)
            .HasColumnName("GuestId")
            .IsRequired()
            .HasConversion(id => id.Value, value => GuestId.Rehydrate(value));
        builder.Property(booking => booking.MenuId)
            .HasColumnName("MenuId")
            .IsRequired()
            .HasConversion(id => id.Value, value => MenuId.Rehydrate(value));

        builder.Property(booking => booking.Status)
            .HasColumnName("Status")
            .HasMaxLength(40)
            .IsRequired()
            .HasConversion(status => status.Name, name => Enumeration.Rehydrate<BookingStatus>(name));

        builder.Property(booking => booking.Slots)
            .HasColumnName("Slots")
            .IsRequired()
            .HasConversion(slots => slots.Value, value => SlotCount.Rehydrate(value));

        // GuestNote wraps a nullable string: convertsNulls keeps null as "no note" instead of
        // materialising a null VO reference, which the aggregate never allows.
#pragma warning disable EF1001 // ValueConverter null-conversion ctor is EF-internal but public fluent overloads cannot express it.
        builder.Property(booking => booking.GuestNote)
            .HasColumnName("GuestNote")
            .HasColumnType("text")
            .IsRequired(false)
            .HasConversion(new ValueConverter<GuestNote?, string?>(
                note => note!.Value,
                value => value == null ? null : GuestNote.Rehydrate(value),
                convertsNulls: true));
#pragma warning restore EF1001

        builder.OwnsOne(booking => booking.DinnerTiming, timing =>
        {
            timing.Property(value => value.StartAtUtc)
                .HasColumnName("DinnerTimingStartAt")
                .HasColumnType("timestamp with time zone")
                .IsRequired();
            timing.Property(value => value.TimeZone)
                .HasColumnName("DinnerTimingTimeZone")
                .HasMaxLength(64)
                .IsRequired();
        });
        builder.Navigation(booking => booking.DinnerTiming).IsRequired();

        builder.OwnsOne(booking => booking.CancellationPolicy, policy =>
        {
            policy.Property(value => value.Type)
                .HasColumnName("CancellationPolicyType")
                .HasMaxLength(20)
                .IsRequired()
                .HasConversion(type => type.Name, name => Enumeration.Rehydrate<CancellationPolicyTypeVo>(name));
            policy.Property(value => value.FreeCancellationHoursBeforeStart)
                .HasColumnName("FreeCancellationHoursBeforeStart")
                .IsRequired();
        });
        builder.Navigation(booking => booking.CancellationPolicy).IsRequired();

        builder.Property(booking => booking.BookingMode)
            .HasColumnName("BookingMode")
            .HasMaxLength(30)
            .IsRequired()
            .HasConversion(mode => mode.Name, name => Enumeration.Rehydrate<BookingModeVo>(name));

#pragma warning disable EF1001 // ValueConverter null-conversion ctor is EF-internal but public fluent overloads cannot express it.
        builder.Property(booking => booking.ApprovalDeadline)
            .HasColumnName("ApprovalDeadline")
            .HasColumnType("timestamp with time zone")
            .IsRequired(false)
            .HasConversion(new ValueConverter<ApprovalDeadline?, DateTime?>(
                deadline => deadline == null ? null : deadline.ExpiresAtUtc,
                value => value == null ? null : ApprovalDeadline.Rehydrate(value.Value),
                convertsNulls: true));
#pragma warning restore EF1001

        builder.OwnsOne(booking => booking.Decision, decision =>
        {
            decision.Property(value => value.DecidedAtUtc)
                .HasColumnName("DecisionAt")
                .HasColumnType("timestamp with time zone");
            decision.Property(value => value.DecidedBy)
                .HasColumnName("DecisionBy")
                .HasMaxLength(20)
                .HasConversion(by => by.Name, name => Enumeration.Rehydrate<DecisionBy>(name));
            decision.Property(value => value.Reason)
                .HasColumnName("DecisionReason")
                .HasColumnType("text");
        });

        builder.OwnsOne(booking => booking.Cancellation, cancellation =>
        {
            cancellation.Property(value => value.CancelledAtUtc)
                .HasColumnName("CancelledAt")
                .HasColumnType("timestamp with time zone");
            cancellation.Property(value => value.CancelledBy)
                .HasColumnName("CancelledBy")
                .HasMaxLength(20)
                .HasConversion(by => by.Name, name => Enumeration.Rehydrate<DecisionBy>(name));
            cancellation.Property(value => value.Reason)
                .HasColumnName("CancellationReason")
                .HasColumnType("text");
            cancellation.Property(value => value.Late)
                .HasColumnName("CancellationLate")
                .IsRequired();
        });

        builder.OwnsMany(booking => booking.Attendees, attendees =>
        {
            attendees.ToTable("BookingAttendees");
            attendees.WithOwner().HasForeignKey("BookingId");
            attendees.HasKey(attendee => attendee.Id);

            attendees.Property(attendee => attendee.Id)
                .ValueGeneratedNever()
                .HasConversion(id => id.Value, value => AttendeeId.Rehydrate(value));
            attendees.Property(attendee => attendee.DisplayName)
                .HasColumnName("DisplayName")
                .HasMaxLength(200)
                .IsRequired();
            attendees.Property(attendee => attendee.DietaryNote)
                .HasColumnName("DietaryNote")
                .HasColumnType("text");
            attendees.Property(attendee => attendee.IsPrimary)
                .HasColumnName("IsPrimary")
                .IsRequired();

            attendees.HasIndex("BookingId")
                .HasDatabaseName("IX_BookingAttendees_BookingId");
        });
        builder.Navigation(booking => booking.Attendees)
            .HasField("_attendees")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsOne(booking => booking.Bill, bill =>
        {
            bill.ToTable("BookingBills");
            bill.WithOwner().HasForeignKey("BookingId");
            bill.HasKey(billEntity => billEntity.Id);
            bill.Property(billEntity => billEntity.Id)
                .ValueGeneratedNever()
                .HasConversion(id => id.Value, value => BillId.Rehydrate(value));
            bill.HasIndex("BookingId")
                .HasDatabaseName("UX_BookingBills_BookingId")
                .IsUnique();

            bill.Property(billEntity => billEntity.Currency)
                .HasColumnName("Currency")
                .HasMaxLength(3)
                .IsRequired();
            bill.OwnsOne(billEntity => billEntity.PriceBasis, basis =>
            {
                basis.OwnsOne(value => value.PricePerSlot, price =>
                {
                    price.Property(value => value.Amount)
                        .HasColumnName("PricePerSlotAmount")
                        .HasColumnType("bigint")
                        .HasConversion(amount => (long)amount, value => (int)value)
                        .IsRequired();
                    price.Property(value => value.Currency)
                        .HasColumnName("Currency")
                        .HasMaxLength(3)
                        .IsRequired();
                });
                basis.Property(value => value.PricingVersion)
                    .HasColumnName("PricingVersion")
                    .IsRequired();
                basis.Property(value => value.PlatformFeeRate)
                    .HasColumnName("PlatformFeeRate")
                    .HasPrecision(6, 5)
                    .IsRequired();
                basis.Property(value => value.TaxRate)
                    .HasColumnName("TaxRate")
                    .HasPrecision(6, 5)
                    .IsRequired();
            });

            // Money currency is stored once on the bill; only minor-unit amounts are columns.
            bill.OwnsOne(billEntity => billEntity.Subtotal, money => MapMoneyAmount(money, "Subtotal"));
            bill.OwnsOne(billEntity => billEntity.PlatformFee, money => MapMoneyAmount(money, "PlatformFee"));
            bill.OwnsOne(billEntity => billEntity.Tax, money => MapMoneyAmount(money, "Tax"));
            bill.OwnsOne(billEntity => billEntity.Total, money => MapMoneyAmount(money, "Total"));

            bill.Property(billEntity => billEntity.PaymentMode)
                .HasColumnName("PaymentMode")
                .HasMaxLength(20)
                .IsRequired()
                .HasConversion(mode => mode.Name, name => Enumeration.Rehydrate<PaymentMode>(name));
            bill.Property(billEntity => billEntity.CalculatedAtUtc)
                .HasColumnName("CalculatedAt")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            bill.OwnsMany(billEntity => billEntity.Lines, line =>
            {
                line.ToTable("BookingBillLines");
                line.WithOwner().HasForeignKey("BillId");
                line.HasKey("BillId", nameof(BillLine.Code));

                line.Property(lineEntity => lineEntity.Code)
                    .HasColumnName("Code")
                    .HasMaxLength(20)
                    .IsRequired()
                    .HasConversion(code => code.Name, name => Enumeration.Rehydrate<BillLineCodeVo>(name));
                line.Property(lineEntity => lineEntity.Description)
                    .HasColumnName("Description")
                    .HasMaxLength(500)
                    .IsRequired();
                line.Property(lineEntity => lineEntity.Quantity)
                    .HasColumnName("Quantity")
                    .IsRequired();
                line.Property(lineEntity => lineEntity.UnitAmount)
                    .HasColumnName("UnitAmount")
                    .HasColumnType("bigint")
                    .HasConversion(
                        amount => amount == null ? null : (long?)amount.Value,
                        value => value == null ? null : (int)value.Value);
                line.Property(lineEntity => lineEntity.Rate)
                    .HasColumnName("Rate")
                    .HasPrecision(6, 5);
                line.Property(lineEntity => lineEntity.Amount)
                    .HasColumnName("Amount")
                    .HasColumnType("bigint")
                    .HasConversion(amount => (long)amount, value => (int)value)
                    .IsRequired();
            });
            bill.Navigation(billEntity => billEntity.Lines)
                .HasField("_lines")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Navigation(booking => booking.Bill).IsRequired();

        builder.Property(booking => booking.Version)
            .HasColumnName("Version")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(booking => booking.CreatedAtUtc)
            .HasColumnName("CreatedAt")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(booking => booking.UpdatedAtUtc)
            .HasColumnName("UpdatedAt")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        // I-BKG-6: at most one active booking per (guest, dinner) plus read-side indexes.
        builder.HasIndex(booking => new { booking.GuestId, booking.DinnerId })
            .HasDatabaseName("UX_Bookings_GuestId_DinnerId_Active")
            .IsUnique()
            .HasFilter("\"Status\" IN ('REQUESTED', 'PENDING_HOST_APPROVAL', 'CONFIRMED')");
        builder.HasIndex(booking => new { booking.DinnerId, booking.Status })
            .HasDatabaseName("IX_Bookings_DinnerId_Status");
        builder.HasIndex(booking => booking.GuestId)
            .HasDatabaseName("IX_Bookings_GuestId");
        builder.HasIndex(booking => new { booking.Status, booking.ApprovalDeadline })
            .HasDatabaseName("IX_Bookings_Status_ApprovalDeadline");

        // In-memory only; never persisted.
        builder.Ignore(booking => booking.DomainEvents);
    }

    private static void MapMoneyAmount(
        OwnedNavigationBuilder<Bill, Domain.Common.ValueObjects.Money> money, string columnName)
    {
        money.Property(value => value.Amount)
            .HasColumnName(columnName)
            .HasColumnType("bigint")
            .HasConversion(amount => (long)amount, value => (int)value)
            .IsRequired();
        // The same ISO code is stored once on the bill; all Money instances read that column.
        money.Property(value => value.Currency)
            .HasColumnName("Currency")
            .HasMaxLength(3)
            .IsRequired();
    }






}

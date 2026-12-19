using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.Entities;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for ReviewOpportunity (I-REV-1..3). Slots are owned entities so a single
/// opportunity and its eligibility rights are loaded and written as one aggregate.
/// </summary>
public sealed class ReviewOpportunityConfiguration
    : IEntityTypeConfiguration<ReviewOpportunity>
{
    public void Configure(EntityTypeBuilder<ReviewOpportunity> builder)
    {
        builder.ToTable("ReviewOpportunities");

        builder.HasKey(opportunity => opportunity.Id);
        builder.Property(opportunity => opportunity.Id)
            .ValueGeneratedNever()
            .HasConversion(id => id.Value, value => OpportunityId.Rehydrate(value));

        builder.Property(opportunity => opportunity.BookingId)
            .HasColumnName("BookingId")
            .IsRequired()
            .HasConversion(id => id.Value, value => BookingId.Rehydrate(value));
        builder.HasIndex(opportunity => opportunity.BookingId)
            .HasDatabaseName("UX_ReviewOpportunities_BookingId")
            .IsUnique();

        builder.Property(opportunity => opportunity.DinnerId)
            .HasColumnName("DinnerId")
            .IsRequired()
            .HasConversion(id => id.Value, value => DinnerId.Rehydrate(value));
        builder.Property(opportunity => opportunity.HostId)
            .HasColumnName("HostId")
            .IsRequired()
            .HasConversion(id => id.Value, value => HostId.Rehydrate(value));
        builder.Property(opportunity => opportunity.GuestId)
            .HasColumnName("GuestId")
            .IsRequired()
            .HasConversion(id => id.Value, value => GuestId.Rehydrate(value));
        builder.Property(opportunity => opportunity.MenuId)
            .HasColumnName("MenuId")
            .IsRequired()
            .HasConversion(id => id.Value, value => MenuId.Rehydrate(value));

        builder.OwnsOne(opportunity => opportunity.Window, window =>
        {
            window.Property(value => value.OpensAtUtc)
                .HasColumnName("WindowOpensAtUtc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();
            window.Property(value => value.ClosesAtUtc)
                .HasColumnName("WindowClosesAtUtc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();
        });
        builder.Navigation(opportunity => opportunity.Window).IsRequired();

        builder.OwnsMany(opportunity => opportunity.Slots, slots =>
        {
            slots.ToTable("ReviewSlots");
            slots.WithOwner().HasForeignKey("OpportunityId");
            slots.HasKey(slot => slot.Id);

            slots.Property(slot => slot.Id)
                .ValueGeneratedNever()
                .HasConversion(id => id.Value, value => SlotId.Rehydrate(value));

            slots.OwnsOne(slot => slot.Reviewer, reviewer =>
            {
                reviewer.Property(value => value.UserId)
                    .HasColumnName("ReviewerUserId")
                    .IsRequired();
                reviewer.Property(value => value.Role)
                    .HasColumnName("ReviewerRole")
                    .HasMaxLength(20)
                    .IsRequired()
                    .HasConversion(role => role.Name, name => Enumeration.Rehydrate<ReviewerRole>(name));
            });
            slots.Navigation(slot => slot.Reviewer).IsRequired();

            slots.OwnsOne(slot => slot.Subject, subject =>
            {
                subject.Property(value => value.Type)
                    .HasColumnName("SubjectType")
                    .HasMaxLength(20)
                    .IsRequired()
                    .HasConversion(type => type.Name, name => Enumeration.Rehydrate<SubjectType>(name));
                subject.Property(value => value.Id)
                    .HasColumnName("SubjectId")
                    .IsRequired();
            });
            slots.Navigation(slot => slot.Subject).IsRequired();

            slots.Property(slot => slot.Status)
                .HasColumnName("Status")
                .HasMaxLength(20)
                .IsRequired()
                .HasConversion(status => status.Name, name => Enumeration.Rehydrate<SlotStatus>(name));

#pragma warning disable EF1001 // Null-converting ValueConverter ctor is not exposed by the fluent API.
            slots.Property(slot => slot.ReviewId)
                .HasColumnName("ReviewId")
                .HasConversion(new ValueConverter<ReviewId?, Guid?>(
                    id => id == null ? null : id.Value,
                    value => value == null ? null : ReviewId.Rehydrate(value.Value),
                    convertsNulls: true));
#pragma warning restore EF1001

            slots.Property(slot => slot.CompletedAtUtc)
                .HasColumnName("CompletedAtUtc")
                .HasColumnType("timestamp with time zone");

            slots.HasIndex("OpportunityId")
                .HasDatabaseName("IX_ReviewSlots_OpportunityId");
        });
        builder.Navigation(opportunity => opportunity.Slots)
            .HasField("_slots")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(opportunity => opportunity.Version)
            .HasColumnName("Version")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(opportunity => opportunity.CreatedAtUtc)
            .HasColumnName("CreatedAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(opportunity => opportunity.UpdatedAtUtc)
            .HasColumnName("UpdatedAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Ignore(opportunity => opportunity.DomainEvents);
    }
}

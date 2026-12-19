using System.Text.Json;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for the derived RatingSummary. Count, Sum and Average are computed from the
/// persisted bucket distribution and are never stored; processed keys make updates idempotent.
/// </summary>
public sealed class RatingSummaryConfiguration : IEntityTypeConfiguration<RatingSummary>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<RatingSummary> builder)
    {
        builder.ToTable("RatingSummaries");

        builder.HasKey(summary => summary.Id);
        builder.Property(summary => summary.Id)
            .ValueGeneratedNever()
            .HasColumnName("Id")
            .HasMaxLength(80)
            .HasConversion(
                id => id.Value,
                value => RehydrateId(value));

        builder.Property(summary => summary.Distribution)
            .HasColumnName("Distribution")
            .HasColumnType("jsonb")
            .IsRequired()
            .HasConversion(new ValueConverter<Distribution, string>(
                distribution => JsonSerializer.Serialize(
                    new[] { distribution[1], distribution[2], distribution[3], distribution[4], distribution[5] },
                    JsonOptions),
                json => RehydrateDistribution(json)));

        builder.Property(summary => summary.ProcessedReviewKeys)
            .HasField("_processedReviewKeys")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasColumnName("ProcessedReviewKeys")
            .HasColumnType("jsonb")
            .IsRequired()
            .HasConversion(new ValueConverter<IReadOnlyCollection<string>, string>(
                keys => JsonSerializer.Serialize(keys, JsonOptions),
                json => JsonSerializer.Deserialize<List<string>>(json, JsonOptions)!))
            .Metadata.SetValueComparer(CollectionComparers.ForReadOnlyCollection<string>());

        builder.Property(summary => summary.Version)
            .HasColumnName("Version")
            .IsConcurrencyToken()
            .IsRequired();
        builder.Property(summary => summary.UpdatedAtUtc)
            .HasColumnName("UpdatedAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Ignore(summary => summary.Count);
        builder.Ignore(summary => summary.Sum);
        builder.Ignore(summary => summary.Average);
        builder.Ignore(summary => summary.DomainEvents);
    }

    private static Distribution RehydrateDistribution(string json)
    {
        var buckets = JsonSerializer.Deserialize<int[]>(json, JsonOptions)!;
        return Distribution.Rehydrate(
            buckets[0], buckets[1], buckets[2], buckets[3], buckets[4]).Value;
    }

    private static SummaryId RehydrateId(string value)
    {
        var separator = value.IndexOf('#');
        var type = Enumeration.Rehydrate<SubjectType>(value[..separator]);
        var id = Guid.Parse(value[(separator + 1)..]);
        return SummaryId.Rehydrate(SubjectRef.Rehydrate(type, id));
    }
}

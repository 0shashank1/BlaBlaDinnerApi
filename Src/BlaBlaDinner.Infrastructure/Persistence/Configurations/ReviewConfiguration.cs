using System.Text.Json;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.Entities;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for Review (I-REV-4..9). Criteria and moderation reports are stored as jsonb
/// snapshots via DTOs because their domain value objects expose no parameterless constructor.
/// The single reply is an owned entity on the review row.
/// </summary>
public sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("Reviews");

        builder.HasKey(review => review.Id);
        builder.Property(review => review.Id)
            .ValueGeneratedNever()
            .HasConversion(id => id.Value, value => ReviewId.Rehydrate(value));

        builder.Property(review => review.BookingId)
            .HasColumnName("BookingId")
            .IsRequired()
            .HasConversion(id => id.Value, value => BookingId.Rehydrate(value));
        builder.Property(review => review.DinnerId)
            .HasColumnName("DinnerId")
            .IsRequired()
            .HasConversion(id => id.Value, value => DinnerId.Rehydrate(value));

        builder.OwnsOne(review => review.Author, author =>
        {
            author.Property(value => value.UserId)
                .HasColumnName("AuthorUserId")
                .IsRequired();
            author.Property(value => value.Role)
                .HasColumnName("AuthorRole")
                .HasMaxLength(20)
                .IsRequired()
                .HasConversion(role => role.Name, name => Enumeration.Rehydrate<ReviewerRole>(name));
        });
        builder.Navigation(review => review.Author).IsRequired();

        builder.OwnsOne(review => review.Subject, subject =>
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
        builder.Navigation(review => review.Subject).IsRequired();

        builder.Property(review => review.SubjectOwnerId)
            .HasColumnName("SubjectOwnerId")
            .IsRequired();

        builder.OwnsOne(review => review.Rating, rating =>
        {
            rating.Property(value => value.Overall)
                .HasColumnName("Overall")
                .IsRequired()
                .HasConversion(score => score.Value, value => RatingScore.Rehydrate(value));

            rating.Ignore(value => value.Criteria);
            rating.Property<List<CriterionScore>>("_criteria")
                .HasColumnName("Criteria")
                .HasColumnType("jsonb")
                .IsRequired()
                .HasConversion(new ValueConverter<List<CriterionScore>, string>(
                    scores => JsonSerializer.Serialize(
                        scores.Select(score => new CriterionScoreDto(
                            score.Criterion.Name, score.Score.Value)).ToList(), JsonOptions),
                    json => JsonSerializer.Deserialize<List<CriterionScoreDto>>(json, JsonOptions)!
                        .Select(dto => CriterionScore.Create(
                            Enumeration.Rehydrate<Criterion>(dto.Criterion),
                            RatingScore.Rehydrate(dto.Score)))
                        .ToList()))
                .Metadata.SetValueComparer(CollectionComparers.ForList<CriterionScore>());
        });
        builder.Navigation(review => review.Rating).IsRequired();

        builder.OwnsOne(review => review.Text, text =>
        {
            text.Property(value => value.Title)
                .HasColumnName("Title")
                .HasMaxLength(120);
            text.Property(value => value.Body)
                .HasColumnName("Body")
                .HasColumnType("text")
                .IsRequired();
        });
        builder.Navigation(review => review.Text).IsRequired();

        builder.Property(review => review.Status)
            .HasColumnName("Status")
            .HasMaxLength(20)
            .IsRequired()
            .HasConversion(status => status.Name, name => Enumeration.Rehydrate<ReviewStatus>(name));

        builder.OwnsOne(review => review.Reply, reply =>
        {
            reply.Property(value => value.Id)
                .HasColumnName("ReplyId")
                .ValueGeneratedNever();
            reply.Property(value => value.AuthorId)
                .HasColumnName("ReplyAuthorId")
                .IsRequired();
            reply.Property(value => value.Body)
                .HasColumnName("ReplyBody")
                .HasColumnType("text")
                .IsRequired();
            reply.Property(value => value.RepliedAtUtc)
                .HasColumnName("RepliedAtUtc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();
        });

        builder.Ignore(review => review.Criteria);
        builder.Property(review => review.Reports)
            .HasField("_reports")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasColumnName("Reports")
            .HasColumnType("jsonb")
            .IsRequired()
            .HasConversion(new ValueConverter<IReadOnlyList<ReviewReport>, string>(
                reports => JsonSerializer.Serialize(
                    reports.Select(report => new ReviewReportDto(
                        report.ReporterId, report.Reason, report.ReportedAtUtc)).ToList(), JsonOptions),
                json => JsonSerializer.Deserialize<List<ReviewReportDto>>(json, JsonOptions)!
                    .Select(dto => ReviewReport.Rehydrate(
                        dto.ReporterId, dto.Reason, dto.ReportedAtUtc))
                    .ToList()))
            .Metadata.SetValueComparer(CollectionComparers.For<ReviewReport>());

        builder.Property(review => review.SubmittedAtUtc)
            .HasColumnName("SubmittedAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(review => review.EditableUntilUtc)
            .HasColumnName("EditableUntilUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        // The two indexes over owned Subject columns are declared in the migration with their
        // physical column names: EF cannot express an index whose key includes a nested owned
        // property, and the unique (BookingId, SubjectType) pair enforces I-REV-4 in the database.

        builder.Property(review => review.Version)
            .HasColumnName("Version")
            .IsConcurrencyToken()
            .IsRequired();
        builder.Property(review => review.UpdatedAtUtc)
            .HasColumnName("UpdatedAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Ignore(review => review.DomainEvents);
    }

    private sealed record CriterionScoreDto(string Criterion, int Score);

    private sealed record ReviewReportDto(Guid ReporterId, string Reason, DateTime ReportedAtUtc);
}

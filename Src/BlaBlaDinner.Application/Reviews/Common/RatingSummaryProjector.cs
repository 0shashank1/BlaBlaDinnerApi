using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;

namespace BlaBlaDinner.Application.Reviews.Common;

/// <summary>
/// Applies review score changes to the derived RatingSummary. The domain methods are idempotent
/// per (reviewId, reviewVersion), so at-least-once application is safe. MVP applies the change in
/// the same unit of work because no outbox/inbox pipeline exists yet; swapping in an asynchronous
/// consumer later does not change the domain code.
/// </summary>
internal static class RatingSummaryProjector
{
    public static async Task<ErrorOr<Success>> ApplyAsync(
        IRatingSummaryRepository repository,
        SubjectRef subject,
        Func<RatingSummary, ErrorOr<Success>> change,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var summary = await repository.FindBySubjectAsync(subject, cancellationToken);
        var versionBefore = summary?.Version ?? 0;

        if (summary is null)
        {
            var created = RatingSummary.Create(subject, utcNow);
            if (created.IsError) return created.Errors;

            summary = created.Value;
            var result = change(summary);
            if (result.IsError) return result.Errors;

            await repository.AddAsync(summary, cancellationToken);
            return Result.Success;
        }

        var applied = change(summary);
        if (applied.IsError) return applied.Errors;

        // A duplicate delivery records no new key and leaves the aggregate untouched.
        if (summary.Version == versionBefore) return Result.Success;

        await repository.SaveAsync(summary, versionBefore, cancellationToken);
        return Result.Success;
    }

    /// <summary>
    /// Score replacement on edit. If the derived row is missing (for example after a rebuild),
    /// the current score is seeded from scratch instead of failing with an underflow.
    /// </summary>
    public static async Task<ErrorOr<Success>> ApplyEditAsync(
        IRatingSummaryRepository repository,
        Review review,
        int oldScore,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var summary = await repository.FindBySubjectAsync(review.Subject, cancellationToken);
        if (summary is not null)
        {
            return await ApplyAsync(
                repository,
                review.Subject,
                current => current.Replace(
                    review.Id.Value, review.Version, oldScore, review.Rating.Overall.Value, utcNow),
                utcNow,
                cancellationToken);
        }

        var created = RatingSummary.Create(review.Subject, utcNow);
        if (created.IsError) return created.Errors;

        var add = created.Value.Add(
            review.Id.Value, review.Version, review.Rating.Overall.Value, utcNow);
        if (add.IsError) return add.Errors;

        await repository.AddAsync(created.Value, cancellationToken);
        return Result.Success;
    }

    /// <summary>
    /// I-REV-9: a hidden review no longer contributes to the derived summary. If the derived row
    /// is missing there is nothing to subtract, so this is a safe no-op.
    /// </summary>
    public static async Task<ErrorOr<Success>> ApplyHideAsync(
        IRatingSummaryRepository repository,
        Review review,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var summary = await repository.FindBySubjectAsync(review.Subject, cancellationToken);
        if (summary is null) return Result.Success;

        return await ApplyAsync(
            repository,
            review.Subject,
            current => current.Remove(
                review.Id.Value, review.Version, review.Rating.Overall.Value, utcNow),
            utcNow,
            cancellationToken);
    }

    /// <summary>I-REV-9: restoring a review adds its score back, seeding the row if needed.</summary>
    public static Task<ErrorOr<Success>> ApplyRestoreAsync(
        IRatingSummaryRepository repository,
        Review review,
        DateTime utcNow,
        CancellationToken cancellationToken) =>
        ApplyAsync(
            repository,
            review.Subject,
            current => current.Add(
                review.Id.Value, review.Version, review.Rating.Overall.Value, utcNow),
            utcNow,
            cancellationToken);
}

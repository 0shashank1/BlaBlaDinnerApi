using BlaBlaDinner.Application.Reviews.Queries.ListReviews;
using BlaBlaDinner.Contracts.Reviews;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.Entities;
using BlaBlaDinner.Domain.Reviews.Shared;
using Mapster;

namespace BlaBlaDinner.Api.Common.Mapping;

public class ReviewsMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // Mapster's record adapter requires ConstructUsing to be a NewExpression, so all
        // construction is inline. Null checks use conditional expressions (never ?.) so the
        // expressions remain translatable into compiled mapping delegates.
        config.NewConfig<SubjectRef, ReviewSubjectResponse>()
            .ConstructUsing(src => new ReviewSubjectResponse(src.Type.Name, src.Id));

        config.NewConfig<ReviewerRef, ReviewerResponse>()
            .ConstructUsing(src => new ReviewerResponse(src.UserId, src.Role.Name));

        config.NewConfig<CriterionScore, CriterionScoreResponse>()
            .ConstructUsing(src => new CriterionScoreResponse(src.Criterion.Name, src.Score.Value));

        config.NewConfig<Review, ReviewResponse>()
            .ConstructUsing(src => new ReviewResponse(
                src.Id.Value,
                src.BookingId.Value,
                new ReviewSubjectResponse(src.Subject.Type.Name, src.Subject.Id),
                src.Rating.Overall.Value,
                src.Rating.Criteria.Select(c => new CriterionScoreResponse(c.Criterion.Name, c.Score.Value)).ToList(),
                src.Text.Title,
                src.Text.Body,
                src.Status.Name,
                MapReply(src.Reply),
                src.Version,
                src.SubmittedAtUtc,
                src.EditableUntilUtc));

        config.NewConfig<ReviewSlot, ReviewSlotResponse>()
            .ConstructUsing(src => new ReviewSlotResponse(
                src.Id.Value,
                new ReviewerResponse(src.Reviewer.UserId, src.Reviewer.Role.Name),
                new ReviewSubjectResponse(src.Subject.Type.Name, src.Subject.Id),
                src.Status.Name,
                src.ReviewId == null ? (Guid?)null : src.ReviewId.Value));

        config.NewConfig<ReviewOpportunity, ReviewOpportunityResponse>()
            .ConstructUsing(src => new ReviewOpportunityResponse(
                src.BookingId.Value,
                new ReviewWindowResponse(src.Window.OpensAtUtc, src.Window.ClosesAtUtc),
                new List<ReviewSlotResponse>()))
            .Map(dest => dest.Slots, src => src.Slots);

        config.NewConfig<ListReviewsResult, ReviewListResponse>()
            .ConstructUsing(src => new ReviewListResponse(
                new List<ReviewResponse>(),
                new PageResponse(src.NextCursor, src.Limit)))
            .Map(dest => dest.Items, src => src.Items);

        config.NewConfig<RatingSummary, RatingSummaryResponse>()
            .ConstructUsing(src => new RatingSummaryResponse(
                new ReviewSubjectResponse(src.Id.Subject.Type.Name, src.Id.Subject.Id),
                src.Count,
                src.Average,
                new DistributionResponse(
                    src.Distribution[1], src.Distribution[2], src.Distribution[3],
                    src.Distribution[4], src.Distribution[5])));
    }

    private static ReviewReplyResponse? MapReply(BlaBlaDinner.Domain.Reviews.ReviewAggregate.Entities.ReviewReply? reply) =>
        reply is null ? null : new ReviewReplyResponse(reply.Body, reply.RepliedAtUtc);
}

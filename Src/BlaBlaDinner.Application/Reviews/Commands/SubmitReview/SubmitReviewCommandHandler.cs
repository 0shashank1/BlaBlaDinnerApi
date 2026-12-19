using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Reviews.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Commands.SubmitReview;

/// <summary>
/// I-REV-2/4/5/6: the caller must own the slot, the subject must match that slot, only one review
/// per booking and subject is allowed, and self-review is rejected by the aggregate.
/// </summary>
public class SubmitReviewCommandHandler(
    IReviewOpportunityRepository opportunityRepository,
    IReviewRepository reviewRepository,
    IRatingSummaryRepository ratingSummaryRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<SubmitReviewCommand, ErrorOr<Review>>
{
    public async Task<ErrorOr<Review>> Handle(
        SubmitReviewCommand request,
        CancellationToken cancellationToken)
    {
        var bookingId = BookingId.Create(request.BookingId);
        if (bookingId.IsError) return bookingId.Errors;
        var slotId = SlotId.Create(request.SlotId);
        if (slotId.IsError) return slotId.Errors;

        var subject = ReviewSubjectParser.Parse(request.SubjectType, request.SubjectId);
        if (subject.IsError) return subject.Errors;

        var overall = RatingScore.Create(request.Overall);
        if (overall.IsError) return overall.Errors;

        var criteria = ReviewCriteriaParser.Parse(request.Criteria);
        if (criteria.IsError) return criteria.Errors;

        var text = ReviewText.Create(request.Title, request.Body);
        if (text.IsError) return text.Errors;

        var opportunity = await opportunityRepository.FindByBookingIdAsync(
            bookingId.Value, cancellationToken);
        if (opportunity is null) return Errors.Review.OpportunityNotFound;

        var slot = opportunity.Slots.SingleOrDefault(candidate => candidate.Id == slotId.Value);
        if (slot is null) return Errors.Review.SlotNotFound;
        if (slot.Subject != subject.Value)
        {
            return Errors.Review.Invalid("Subject", "Subject does not match the review slot.");
        }

        var expectedRole = subject.Value.Type == SubjectType.Guest
            ? ReviewerRole.Host
            : ReviewerRole.Guest;
        if (slot.Reviewer.Role != expectedRole)
        {
            return Errors.Review.ReviewerMismatch;
        }

        if (await reviewRepository.ExistsByBookingAndSubjectAsync(
                bookingId.Value, subject.Value.Type, cancellationToken))
        {
            return Errors.Review.AlreadySubmitted;
        }

        var subjectOwnerId = subject.Value.Type == SubjectType.Guest
            ? opportunity.GuestId.Value
            : opportunity.HostId.Value;

        var utcNow = dateTimeProvider.UtcNow;
        var review = Review.Submit(
            ReviewId.CreateUnique(),
            bookingId.Value,
            opportunity.DinnerId,
            slot.Reviewer,
            subject.Value,
            subjectOwnerId,
            overall.Value,
            criteria.Value,
            text.Value,
            utcNow);
        if (review.IsError) return review.Errors;

        var expectedOpportunityVersion = opportunity.Version;
        var consume = opportunity.ConsumeSlot(
            slotId.Value, request.ActorUserId, review.Value.Id, utcNow);
        if (consume.IsError) return consume.Errors;

        await reviewRepository.AddAsync(review.Value, cancellationToken);
        await opportunityRepository.SaveAsync(
            opportunity, expectedOpportunityVersion, cancellationToken);

        var projected = await RatingSummaryProjector.ApplyAsync(
            ratingSummaryRepository,
            subject.Value,
            summary => summary.Add(
                review.Value.Id.Value, review.Value.Version, review.Value.Rating.Overall.Value, utcNow),
            utcNow,
            cancellationToken);
        if (projected.IsError) return projected.Errors;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return review.Value;
    }
}

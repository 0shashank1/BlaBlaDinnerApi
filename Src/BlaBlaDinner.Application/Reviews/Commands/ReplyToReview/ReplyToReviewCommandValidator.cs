using FluentValidation;

namespace BlaBlaDinner.Application.Reviews.Commands.ReplyToReview;

public class ReplyToReviewCommandValidator : AbstractValidator<ReplyToReviewCommand>
{
    public ReplyToReviewCommandValidator()
    {
        RuleFor(command => command.ActorUserId).NotEmpty();
        RuleFor(command => command.ReviewId).NotEmpty();
        RuleFor(command => command.Body).NotEmpty().MaximumLength(2000);
    }
}

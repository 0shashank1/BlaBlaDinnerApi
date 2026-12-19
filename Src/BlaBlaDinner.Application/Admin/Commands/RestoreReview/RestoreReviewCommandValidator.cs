using FluentValidation;

namespace BlaBlaDinner.Application.Admin.Commands.RestoreReview;

public class RestoreReviewCommandValidator : AbstractValidator<RestoreReviewCommand>
{
    public RestoreReviewCommandValidator()
    {
        RuleFor(command => command.ActorUserId).NotEmpty();
        RuleFor(command => command.ReviewId).NotEmpty();
    }
}

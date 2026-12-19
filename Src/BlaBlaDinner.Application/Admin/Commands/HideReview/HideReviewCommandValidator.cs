using FluentValidation;

namespace BlaBlaDinner.Application.Admin.Commands.HideReview;

public class HideReviewCommandValidator : AbstractValidator<HideReviewCommand>
{
    public HideReviewCommandValidator()
    {
        RuleFor(command => command.ActorUserId).NotEmpty();
        RuleFor(command => command.ReviewId).NotEmpty();
        RuleFor(command => command.Reason)
            .NotEmpty()
            .MaximumLength(500)
            .WithMessage("Reason must be between 1 and 500 characters.");
    }
}

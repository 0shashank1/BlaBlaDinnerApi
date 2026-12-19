using FluentValidation;

namespace BlaBlaDinner.Application.Reviews.Commands.SubmitReview;

public class SubmitReviewCommandValidator : AbstractValidator<SubmitReviewCommand>
{
    public SubmitReviewCommandValidator()
    {
        RuleFor(command => command.ActorUserId).NotEmpty();
        RuleFor(command => command.BookingId).NotEmpty();
        RuleFor(command => command.SlotId).NotEmpty();
        RuleFor(command => command.SubjectType).NotEmpty();
        RuleFor(command => command.SubjectId).NotEmpty();
        RuleFor(command => command.Overall).InclusiveBetween(1, 5);
        RuleFor(command => command.Title).MaximumLength(120).When(command => command.Title is not null);
        RuleFor(command => command.Body).NotEmpty().MaximumLength(2000);

        RuleForEach(command => command.Criteria).ChildRules(criterion =>
        {
            criterion.RuleFor(value => value.Criterion).NotEmpty();
            criterion.RuleFor(value => value.Score).InclusiveBetween(1, 5);
        });

        RuleFor(command => command.Criteria)
            .Must(criteria => criteria is null ||
                criteria.Select(value => value.Criterion).Distinct().Count() == criteria.Count)
            .WithMessage("A criterion can appear at most once in a review.");
    }
}

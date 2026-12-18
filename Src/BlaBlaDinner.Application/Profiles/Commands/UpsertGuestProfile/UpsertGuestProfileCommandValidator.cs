using FluentValidation;

namespace BlaBlaDinner.Application.Profiles.Commands.UpsertGuestProfile;

public class UpsertGuestProfileCommandValidator : AbstractValidator<UpsertGuestProfileCommand>
{
    public UpsertGuestProfileCommandValidator()
    {
        RuleFor(x => x.UserId.Value).NotEmpty();
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Bio).MaximumLength(1000);
        RuleForEach(x => x.DietaryPreferences).NotEmpty();
        RuleForEach(x => x.Allergies).NotEmpty();
        RuleFor(x => x.HomeBase!.City).NotEmpty().When(x => x.HomeBase is not null);
        RuleFor(x => x.HomeBase!.CountryCode)
            .NotEmpty()
            .Length(2)
            .When(x => x.HomeBase is not null);
    }
}

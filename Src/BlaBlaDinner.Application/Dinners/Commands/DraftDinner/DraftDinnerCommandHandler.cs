using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Dinners.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;
using MediatR;
using MenuIdVo = BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects.MenuId;

namespace BlaBlaDinner.Application.Dinners.Commands.DraftDinner;

public class DraftDinnerCommandHandler(
    IDinnerRepository dinnerRepository,
    IMenuRepository menuRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<DraftDinnerCommand, ErrorOr<Dinner>>
{
    public async Task<ErrorOr<Dinner>> Handle(DraftDinnerCommand request, CancellationToken cancellationToken)
    {
        var hostId = HostId.Create(request.ActorUserId);
        if (hostId.IsError) return hostId.Errors;

        var title = DinnerTitle.Create(request.Title);
        if (title.IsError) return title.Errors;

        var description = DinnerDescription.Create(request.Description);
        if (description.IsError) return description.Errors;

        var menuId = MenuIdVo.Create(request.MenuId);
        if (menuId.IsError) return menuId.Errors;

        var menu = await menuRepository.FindByIdAsync(menuId.Value, cancellationToken);
        if (menu is null) return Errors.Common.NotFound("Menu.NotFound", "Menu was not found.");
        if (menu.HostId.Value != request.ActorUserId) return Errors.Menu.NotOwner;

        var menuRef = MenuRef.Create(menu.Id.Value, menu.Version);
        if (menuRef.IsError) return menuRef.Errors;

        var now = dateTimeProvider.UtcNow;
        var dinner = Dinner.Draft(hostId.Value, title.Value, description.Value, menuRef.Value, now);

        if (request.Schedule is not null)
        {
            var schedule = DinnerSchedule.Create(request.Schedule.StartAtUtc, request.Schedule.EndAtUtc, request.Schedule.TimeZone, request.Schedule.BookingClosesAtUtc);
            if (schedule.IsError) return schedule.Errors;
            var set = dinner.SetSchedule(schedule.Value, request.ActorUserId, now);
            if (set.IsError) return set.Errors;
        }

        if (request.Capacity is not null || request.PricePerSlot is not null)
        {
            if (request.Capacity is null || request.PricePerSlot is null)
                return Errors.Dinner.Invalid("Capacity and price", "Capacity and pricePerSlot must be provided together.");

            var capacity = Capacity.Create(request.Capacity.TotalSlots, request.Capacity.MinSlotsPerBooking, request.Capacity.MaxSlotsPerBooking);
            if (capacity.IsError) return capacity.Errors;
            var price = DinnerParsing.ParseMoney(request.PricePerSlot.Amount, request.PricePerSlot.Currency);
            if (price.IsError) return price.Errors;
            var set = dinner.SetCapacityAndPrice(capacity.Value, price.Value, request.ActorUserId, now);
            if (set.IsError) return set.Errors;
        }

        if (request.BookingPolicy is not null || request.CancellationPolicy is not null)
        {
            if (request.BookingPolicy is null || request.CancellationPolicy is null)
                return Errors.Dinner.Invalid("Policies", "BookingPolicy and cancellationPolicy must be provided together.");

            var mode = DinnerParsing.ParseBookingMode(request.BookingPolicy.Mode);
            if (mode.IsError) return mode.Errors;
            var bookingPolicy = BookingPolicy.Create(mode.Value, request.BookingPolicy.ApprovalTimeoutHours);
            if (bookingPolicy.IsError) return bookingPolicy.Errors;

            var policyType = DinnerParsing.ParseCancellationPolicyType(request.CancellationPolicy.Type);
            if (policyType.IsError) return policyType.Errors;
            var cancellationPolicy = CancellationPolicy.Create(policyType.Value, request.CancellationPolicy.FreeCancellationHoursBeforeStart);
            if (cancellationPolicy.IsError) return cancellationPolicy.Errors;

            var set = dinner.SetPolicies(bookingPolicy.Value, cancellationPolicy.Value, [], [], [], request.ActorUserId, now);
            if (set.IsError) return set.Errors;
        }

        await dinnerRepository.AddAsync(dinner, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return dinner;
    }
}

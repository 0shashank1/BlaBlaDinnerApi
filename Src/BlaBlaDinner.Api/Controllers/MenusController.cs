using Asp.Versioning;
using BlaBlaDinner.Application.Menus.Commands.ActivateMenu;
using BlaBlaDinner.Application.Menus.Commands.AddMenuItem;
using BlaBlaDinner.Application.Menus.Commands.AddMenuSection;
using BlaBlaDinner.Application.Menus.Commands.ArchiveMenu;
using BlaBlaDinner.Application.Menus.Commands.CloneMenu;
using BlaBlaDinner.Application.Menus.Commands.CreateMenu;
using BlaBlaDinner.Application.Menus.Commands.RemoveMenuItem;
using BlaBlaDinner.Application.Menus.Commands.RemoveMenuSection;
using BlaBlaDinner.Application.Menus.Commands.ReorderMenu;
using BlaBlaDinner.Application.Menus.Commands.UpdateMenuItem;
using BlaBlaDinner.Application.Menus.Commands.UpdateMenuSection;
using BlaBlaDinner.Application.Menus.Queries.GetMenu;
using BlaBlaDinner.Application.Menus.Queries.ListMenus;
using BlaBlaDinner.Contracts.Menus;
using BlaBlaDinner.Domain.Common.Errors;
using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlaBlaDinner.Api.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
[Authorize(Roles = "HOST")]
public class MenusController(ISender mediator, IMapper mapper) : ApiController
{
    private readonly ISender _mediator = mediator;
    private readonly IMapper _mapper = mapper;

    /// <summary>Designed create endpoint: host is taken from the access token.</summary>
    [HttpPost("menus")]
    public async Task<IActionResult> CreateMenu(CreateMenuRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = _mapper.Map<CreateMenuCommand>(request) with
        {
            ActorUserId = userId.Value,
            HostId = null
        };

        var result = await _mediator.Send(command);
        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    /// <summary>Compatibility route; hostId must match the access token.</summary>
    [HttpPost("hosts/{hostId}/menus")]
    public async Task<IActionResult> CreateMenuForHost(CreateMenuRequest request, string hostId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = _mapper.Map<CreateMenuCommand>(request) with
        {
            ActorUserId = userId.Value,
            HostId = hostId
        };

        var result = await _mediator.Send(command);
        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    [HttpGet("menus")]
    public async Task<IActionResult> ListMyMenus()
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new ListMenusQuery(userId.Value));
        return result.Match(
            menus => Ok(menus.Select(_mapper.Map<MenuResponse>).ToList()),
            errors => Problem(errors));
    }

    [HttpGet("menus/{menuId:guid}")]
    public async Task<IActionResult> GetMenu(Guid menuId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new GetMenuQuery(userId.Value, menuId));
        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    [HttpPost("menus/{menuId:guid}/sections")]
    public async Task<IActionResult> AddSection(Guid menuId, AddMenuSectionRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new AddMenuSectionCommand(
            userId.Value, menuId, request.Name, request.CourseType, request.Description));

        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    [HttpPut("menus/{menuId:guid}/sections/{sectionId:guid}")]
    public async Task<IActionResult> UpdateSection(Guid menuId, Guid sectionId, UpdateMenuSectionRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new UpdateMenuSectionCommand(
            userId.Value, menuId, sectionId, request.Name, request.Description));

        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    [HttpDelete("menus/{menuId:guid}/sections/{sectionId:guid}")]
    public async Task<IActionResult> RemoveSection(Guid menuId, Guid sectionId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new RemoveMenuSectionCommand(userId.Value, menuId, sectionId));
        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    [HttpPost("menus/{menuId:guid}/sections/{sectionId:guid}/items")]
    public async Task<IActionResult> AddItem(Guid menuId, Guid sectionId, AddMenuItemRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new AddMenuItemCommand(
            userId.Value, menuId, sectionId, request.Name, request.Description,
            request.DietaryTags, request.Allergens, request.SpiceLevel));

        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    [HttpPut("menus/{menuId:guid}/sections/{sectionId:guid}/items/{itemId:guid}")]
    public async Task<IActionResult> UpdateItem(Guid menuId, Guid sectionId, Guid itemId, UpdateMenuItemRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new UpdateMenuItemCommand(
            userId.Value, menuId, sectionId, itemId, request.Name, request.Description,
            request.DietaryTags, request.Allergens, request.SpiceLevel));

        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    [HttpDelete("menus/{menuId:guid}/sections/{sectionId:guid}/items/{itemId:guid}")]
    public async Task<IActionResult> RemoveItem(Guid menuId, Guid sectionId, Guid itemId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new RemoveMenuItemCommand(userId.Value, menuId, sectionId, itemId));
        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    [HttpPost("menus/{menuId:guid}/reorder")]
    public async Task<IActionResult> Reorder(Guid menuId, ReorderMenuRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var itemOrder = (request.ItemOrder ?? [])
            .ToDictionary(x => x.SectionId, x => (IReadOnlyList<Guid>)x.ItemIds);

        var result = await _mediator.Send(new ReorderMenuCommand(
            userId.Value, menuId, request.SectionOrder ?? [], itemOrder));

        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    [HttpPost("menus/{menuId:guid}/activate")]
    public async Task<IActionResult> Activate(Guid menuId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new ActivateMenuCommand(userId.Value, menuId));
        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    [HttpPost("menus/{menuId:guid}/archive")]
    public async Task<IActionResult> Archive(Guid menuId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new ArchiveMenuCommand(userId.Value, menuId));
        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }

    [HttpPost("menus/{menuId:guid}/clone")]
    public async Task<IActionResult> Clone(Guid menuId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new CloneMenuCommand(userId.Value, menuId));
        return result.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors));
    }
}

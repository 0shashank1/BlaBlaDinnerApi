using BlaBlaDinner.Contracts.Menus;
using MapsterMapper;
using Microsoft.AspNetCore.Mvc;
using BlaBlaDinner.Application.Menus.Commands.CreateMenu;
using MediatR;

namespace BlaBlaDinner.Api.Controllers;


[Route("hosts/{hostId}/menus")]
public class MenusController(ISender mediator, IMapper mapper) : ApiController
{
    private readonly IMapper _mapper = mapper;

    private readonly ISender _mediator = mediator;


    [HttpPost]
    public async Task<IActionResult> CreateMenu(
        CreateMenuRequest request,
        string hostId )
    {

        var command = _mapper.Map<CreateMenuCommand>((request, hostId));

        var createMenuResult = await _mediator.Send(command);


        return createMenuResult.Match(
            menu => Ok(_mapper.Map<MenuResponse>(menu)),
            errors => Problem(errors)
        );

    }
}

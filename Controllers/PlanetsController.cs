using MediatR;
using Microsoft.AspNetCore.Mvc;
using StarboundHorizons.Application.Features.Planets.Queries;
using StarboundHorizons.Application.DTOs;

namespace StarboundHorizons.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlanetsController : ControllerBase
{
    private readonly IMediator _mediator;

    public PlanetsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("player/{playerId:guid}")]
    public async Task<ActionResult<List<PlanetDto>>> GetPlayerPlanets(Guid playerId)
    {
        var result = await _mediator.Send(new GetPlayerPlanetsQuery(playerId));
        
        if (!result.IsSuccess)
            return BadRequest(result.Error);
            
        return Ok(result.Value);
    }
}

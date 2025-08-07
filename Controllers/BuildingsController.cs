using MediatR;
using Microsoft.AspNetCore.Mvc;
using StarboundHorizons.Application.Features.Buildings.Commands;
using StarboundHorizons.Core.Enums;

namespace StarboundHorizons.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BuildingsController : ControllerBase
{
    private readonly IMediator _mediator;

    public BuildingsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("build")]
    public async Task<ActionResult<string>> BuildBuilding([FromBody] BuildBuildingRequest request)
    {
        var command = new BuildBuildingCommand(request.PlanetId, request.BuildingType);
        var result = await _mediator.Send(command);
        
        if (!result.IsSuccess)
            return BadRequest(result.Error);
            
        return Ok(result.Value);
    }
}

public record BuildBuildingRequest(Guid PlanetId, BuildingType BuildingType);

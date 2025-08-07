using MediatR;
using Microsoft.AspNetCore.Mvc;
using StarboundHorizons.Application.Features.Players.Queries;
using StarboundHorizons.Application.Features.Players.Commands;
using StarboundHorizons.Application.DTOs;

namespace StarboundHorizons.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlayersController : ControllerBase
{
    private readonly IMediator _mediator;

    public PlayersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PlayerDto>> GetPlayer(Guid id)
    {
        var result = await _mediator.Send(new GetPlayerQuery(id));
        
        if (!result.IsSuccess)
            return NotFound(result.Error);
            
        return Ok(result.Value);
    }

    [HttpPost]
    public async Task<ActionResult<PlayerDto>> CreatePlayer([FromBody] CreatePlayerRequest request)
    {
        var command = new CreatePlayerCommand(request.Name, request.Email);
        var result = await _mediator.Send(command);
        
        if (!result.IsSuccess)
            return BadRequest(result.Error);
            
        return CreatedAtAction(nameof(GetPlayer), new { id = result.Value!.Id }, result.Value);
    }
}

public record CreatePlayerRequest(string Name, string Email);

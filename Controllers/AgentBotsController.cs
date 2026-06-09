using AgentBotDemo.DTOs;
using AgentBotDemo.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgentBotDemo.Controllers;

[ApiController]
[Route("api/agent-bots")]
public class AgentBotsController(AgentBotService agentBotService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? filterText,
        [FromQuery] bool? isActive,
        [FromQuery] string? botType,
        CancellationToken cancellationToken)
    {
        var result = await agentBotService.GetAllAsync(
            filterText,
            isActive,
            botType,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{agentBotId:int}")]
    public async Task<IActionResult> GetById(
        int agentBotId,
        CancellationToken cancellationToken)
    {
        var result = await agentBotService.GetByIdAsync(agentBotId, cancellationToken);

        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    [Consumes("application/json")]
    public async Task<IActionResult> Create(
        [FromBody] CreateAgentBotDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await agentBotService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { agentBotId = result.AgentBotId }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{agentBotId:int}")]
    [Consumes("application/json")]
    public async Task<IActionResult> Update(
        int agentBotId,
        [FromBody] UpdateAgentBotDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await agentBotService.UpdateAsync(agentBotId, request, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{agentBotId:int}")]
    public async Task<IActionResult> Delete(
        int agentBotId,
        CancellationToken cancellationToken)
    {
        var deleted = await agentBotService.DeleteAsync(agentBotId, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}

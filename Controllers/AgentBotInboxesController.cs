using AgentBotDemo.DTOs;
using AgentBotDemo.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgentBotDemo.Controllers;

[ApiController]
[Route("api/inboxes/{inboxId:int}/agent-bot")]
public class AgentBotInboxesController(AgentBotInboxService agentBotInboxService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetByInbox(
        int inboxId,
        CancellationToken cancellationToken)
    {
        var result = await agentBotInboxService.GetByInboxAsync(inboxId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    [Consumes("application/json")]
    public async Task<IActionResult> Assign(
        int inboxId,
        [FromBody] AssignAgentBotToInboxDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await agentBotInboxService.AssignAsync(inboxId, request, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete]
    public async Task<IActionResult> Remove(
        int inboxId,
        CancellationToken cancellationToken)
    {
        var removed = await agentBotInboxService.RemoveAsync(inboxId, cancellationToken);
        return removed ? NoContent() : NotFound();
    }
}

using AgentBotDemo.DTOs;
using AgentBotDemo.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgentBotDemo.Controllers;

[ApiController]
[Route("api/inboxes/{inboxId:int}/messages")]
public class MessagesController(MessageSimulationService messageSimulationService) : ControllerBase
{
    [HttpPost]
    [Consumes("application/json")]
    public async Task<IActionResult> CreateIncomingMessage(
        int inboxId,
        [FromBody] IncomingMessageDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await messageSimulationService.CreateIncomingMessageAsync(
                inboxId,
                request,
                cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new { error = ex.Message });
        }
    }
}

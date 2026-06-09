using AgentBotDemo.DTOs;
using AgentBotDemo.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgentBotDemo.Controllers;

[ApiController]
[Route("api/agent-bot-webhook")]
public class AgentBotWebhookController(GeminiChatService geminiChatService) : ControllerBase
{
    [HttpPost("gemini")]
    [Consumes("application/json")]
    public async Task<IActionResult> ReceiveFromAgentBot(
        [FromBody] AgentBotWebhookPayloadDto payload,
        CancellationToken cancellationToken)
    {
        if (payload.Event != "message_created")
        {
            return Ok(new { success = true, ignored = true, reason = "event_not_supported" });
        }

        if (payload.Message is null)
        {
            return BadRequest(new { error = "Message payload is required." });
        }

        if (!string.Equals(payload.Message.MessageType, "incoming", StringComparison.OrdinalIgnoreCase))
        {
            return Ok(new { success = true, ignored = true, reason = "message_is_not_incoming" });
        }

        var reply = await geminiChatService.GenerateReplyAsync(
            payload.Message.Content,
            cancellationToken);

        return Ok(new
        {
            success = true,
            provider = "gemini",
            reply
        });
    }
}

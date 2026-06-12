using AgentBotDemo.DTOs;
using AgentBotDemo.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace AgentBotDemo.Controllers;

[ApiController]
[Route("api/agent-bot-webhook")]
public class AgentBotWebhookController(
    GeminiChatService geminiChatService,
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    ILogger<AgentBotWebhookController> logger) : ControllerBase
{
    private static readonly Action<ILogger, string, bool, Exception?> _logConfig =
        LoggerMessage.Define<string, bool>(
            LogLevel.Information, new EventId(1, "Config"),
            "Callback config — BaseUrl: {BaseUrl}, Token present: {HasToken}");

    private static readonly Action<ILogger, string, int, int, Exception?> _logPosting =
        LoggerMessage.Define<string, int, int>(
            LogLevel.Information, new EventId(2, "Posting"),
            "Posting reply — URL: {Url}, AccountId: {AccountId}, ConversationId: {ConversationId}");

    private static readonly Action<ILogger, int, string, Exception?> _logResponse =
        LoggerMessage.Define<int, string>(
            LogLevel.Information, new EventId(3, "Response"),
            "Callback response — Status: {StatusCode}, Body: {Body}");

    private static readonly Action<ILogger, int, Exception?> _logNonSuccess =
        LoggerMessage.Define<int>(
            LogLevel.Warning, new EventId(4, "NonSuccess"),
            "Callback returned non-success status {StatusCode}");

    private static readonly Action<ILogger, string, Exception?> _logPostFailed =
        LoggerMessage.Define<string>(
            LogLevel.Error, new EventId(5, "PostFailed"),
            "Failed to post reply at {Url}");

    private static readonly Action<ILogger, bool, bool, bool, bool, Exception?> _logSkipped =
        LoggerMessage.Define<bool, bool, bool, bool>(
            LogLevel.Information, new EventId(6, "Skipped"),
            "Skipping callback — BaseUrl: {HasUrl}, Token: {HasToken}, Account: {HasAccount}, Conversation: {HasConversation}");

    [HttpPost("gemini")]
    [Consumes("application/json")]
    public async Task<IActionResult> ReceiveFromAgentBot(
        [FromBody] AgentBotWebhookPayloadDto payload,
        CancellationToken cancellationToken)
    {
        if (payload.Event != "message_created")
            return Ok(new { success = true, ignored = true, reason = "event_not_supported" });

        if (!string.Equals(payload.MessageType, "incoming", StringComparison.OrdinalIgnoreCase))
            return Ok(new { success = true, ignored = true, reason = "message_is_not_incoming" });

        if (string.IsNullOrWhiteSpace(payload.Content))
            return BadRequest(new { error = "Message content is required." });

        var reply = await geminiChatService.GenerateReplyAsync(
            payload.Content,
            cancellationToken);

        var chatwootBaseUrl = configuration["CHATWOOT_BASE_URL"];
        var botAccessToken = configuration["CHATWOOT_BOT_ACCESS_TOKEN"];

        _logConfig(logger, chatwootBaseUrl ?? "(not set)", !string.IsNullOrEmpty(botAccessToken), null);

        if (!string.IsNullOrEmpty(chatwootBaseUrl) && !string.IsNullOrEmpty(botAccessToken)
            && payload.Account is not null && payload.Conversation is not null)
        {
            var messagesUrl = $"{chatwootBaseUrl}/api/v1/accounts/{payload.Account.Id}" +
                              $"/conversations/{payload.Conversation.Id}/messages";

            _logPosting(logger, messagesUrl, payload.Account.Id, payload.Conversation.Id, null);

            try
            {
                var httpClient = httpClientFactory.CreateClient();
                httpClient.DefaultRequestHeaders.Add("api_access_token", botAccessToken);

                var body = JsonSerializer.Serialize(new { content = reply, @private = false });
                var response = await httpClient.PostAsync(
                    messagesUrl,
                    new StringContent(body, Encoding.UTF8, "application/json"),
                    cancellationToken);

                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logResponse(logger, (int)response.StatusCode, responseBody, null);

                if (!response.IsSuccessStatusCode)
                    _logNonSuccess(logger, (int)response.StatusCode, null);
            }
            catch (Exception ex)
            {
                _logPostFailed(logger, messagesUrl, ex);
            }
        }
        else
        {
            _logSkipped(
                logger,
                !string.IsNullOrEmpty(chatwootBaseUrl),
                !string.IsNullOrEmpty(botAccessToken),
                payload.Account is not null,
                payload.Conversation is not null,
                null);
        }

        return Ok(new { success = true, provider = "gemini", reply });
    }
}

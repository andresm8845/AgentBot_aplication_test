namespace AgentBotDemo.DTOs;

public class MessageSimulationResultDto
{
    public bool Success { get; set; }
    public string Status { get; set; } = string.Empty;
    public int InboxId { get; set; }
    public int ConversationId { get; set; }
    public string IncomingMessage { get; set; } = string.Empty;
    public string? WebhookUrl { get; set; }
    public string? WebhookRawResponse { get; set; }
}

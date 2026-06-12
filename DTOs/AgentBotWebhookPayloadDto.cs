using System.Text.Json.Serialization;

namespace AgentBotDemo.DTOs;

public class AgentBotWebhookPayloadDto
{
    public string Event { get; set; } = string.Empty;
    public long Id { get; set; }
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("message_type")]
    public string MessageType { get; set; } = string.Empty;

    public WebhookAccountDto? Account { get; set; }
    public WebhookInboxDto? Inbox { get; set; }
    public WebhookConversationDto? Conversation { get; set; }
    public WebhookAgentBotDto? AgentBot { get; set; }
}

public class WebhookAccountDto
{
    public int Id { get; set; }
}

public class WebhookInboxDto
{
    public int Id { get; set; }
}

public class WebhookConversationDto
{
    public int Id { get; set; }
}


public class WebhookAgentBotDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

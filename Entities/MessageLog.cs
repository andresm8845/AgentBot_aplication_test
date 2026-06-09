namespace AgentBotDemo.Entities;

public class MessageLog
{
    public int MessageLogId { get; set; }

    public int InboxId { get; set; }
    public int ConversationId { get; set; }

    public string Content { get; set; } = string.Empty;
    public string MessageType { get; set; } = "incoming";

    public DateTime CreatedAt { get; set; }
}

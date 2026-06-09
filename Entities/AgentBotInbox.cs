namespace AgentBotDemo.Entities;

public class AgentBotInbox
{
    public int AgentBotInboxId { get; set; }

    public int InboxId { get; set; }
    public int AgentBotId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public AgentBot? AgentBot { get; set; }
}

using AgentBotDemo.Entities;

namespace AgentBotDemo.DTOs;

public class AgentBotInboxDto
{
    public int AgentBotInboxId { get; set; }
    public int InboxId { get; set; }
    public int AgentBotId { get; set; }
    public string? AgentBotName { get; set; }

    public static AgentBotInboxDto FromEntity(AgentBotInbox entity)
    {
        return new AgentBotInboxDto
        {
            AgentBotInboxId = entity.AgentBotInboxId,
            InboxId = entity.InboxId,
            AgentBotId = entity.AgentBotId,
            AgentBotName = entity.AgentBot?.Name
        };
    }
}

namespace AgentBotDemo.Entities;

public class AgentBot
{
    public int AgentBotId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public string OutgoingUrl { get; set; } = string.Empty;
    public string BotType { get; set; } = "webhook";

    public string AccessToken { get; set; } = string.Empty;
    public string Secret { get; set; } = string.Empty;

    public string? AvatarUrl { get; set; }
    public string? BotConfig { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public List<AgentBotInbox> InboxAssignments { get; set; } = [];
}

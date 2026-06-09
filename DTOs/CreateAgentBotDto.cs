namespace AgentBotDemo.DTOs;

public class CreateAgentBotDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public string OutgoingUrl { get; set; } = string.Empty;
    public string BotType { get; set; } = "webhook";

    public string? AvatarUrl { get; set; }
    public string? BotConfig { get; set; }
}

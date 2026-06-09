using AgentBotDemo.Entities;

namespace AgentBotDemo.DTOs;

public class AgentBotDto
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

    public bool IsActive { get; set; }

    public static AgentBotDto FromEntity(AgentBot entity)
    {
        return new AgentBotDto
        {
            AgentBotId = entity.AgentBotId,
            Name = entity.Name,
            Description = entity.Description,
            OutgoingUrl = entity.OutgoingUrl,
            BotType = entity.BotType,
            AccessToken = entity.AccessToken,
            Secret = entity.Secret,
            AvatarUrl = entity.AvatarUrl,
            BotConfig = entity.BotConfig,
            IsActive = entity.IsActive
        };
    }
}

using System.Security.Cryptography;
using AgentBotDemo.Data;
using AgentBotDemo.DTOs;
using AgentBotDemo.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgentBotDemo.Services;

public class AgentBotService(AppDbContext dbContext)
{
    public async Task<List<AgentBotDto>> GetAllAsync(
        string? filterText = null,
        bool? isActive = null,
        string? botType = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.AgentBots.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filterText))
        {
            query = query.Where(x =>
                x.Name.Contains(filterText) ||
                x.OutgoingUrl.Contains(filterText) ||
                x.BotType.Contains(filterText));
        }

        if (isActive.HasValue)
        {
            query = query.Where(x => x.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(botType))
        {
            query = query.Where(x => x.BotType == botType);
        }

        var items = await query
            .OrderBy(x => x.AgentBotId)
            .ToListAsync(cancellationToken);

        return items.Select(AgentBotDto.FromEntity).ToList();
    }

    public async Task<AgentBotDto?> GetByIdAsync(
        int agentBotId,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.AgentBots
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AgentBotId == agentBotId, cancellationToken);

        return entity is null ? null : AgentBotDto.FromEntity(entity);
    }

    public async Task<AgentBotDto> CreateAsync(
        CreateAgentBotDto input,
        CancellationToken cancellationToken = default)
    {
        ValidateCreateOrUpdate(input.Name, input.OutgoingUrl, input.BotType);

        var entity = new AgentBot
        {
            Name = input.Name.Trim(),
            Description = input.Description,
            OutgoingUrl = input.OutgoingUrl.Trim(),
            BotType = string.IsNullOrWhiteSpace(input.BotType) ? "webhook" : input.BotType.Trim(),
            AvatarUrl = input.AvatarUrl,
            BotConfig = NormalizeBotConfig(input.BotConfig),
            AccessToken = GenerateSecureToken(),
            Secret = GenerateSecureToken(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await dbContext.AgentBots.AddAsync(entity, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        return AgentBotDto.FromEntity(entity);
    }

    public async Task<AgentBotDto?> UpdateAsync(
        int agentBotId,
        UpdateAgentBotDto input,
        CancellationToken cancellationToken = default)
    {
        ValidateCreateOrUpdate(input.Name, input.OutgoingUrl, input.BotType);

        var entity = await dbContext.AgentBots
            .FirstOrDefaultAsync(x => x.AgentBotId == agentBotId, cancellationToken);

        if (entity is null)
        {
            return null;
        }

        entity.Name = input.Name.Trim();
        entity.Description = input.Description;
        entity.OutgoingUrl = input.OutgoingUrl.Trim();
        entity.BotType = string.IsNullOrWhiteSpace(input.BotType) ? "webhook" : input.BotType.Trim();
        entity.AvatarUrl = input.AvatarUrl;
        entity.BotConfig = NormalizeBotConfig(input.BotConfig);
        entity.IsActive = input.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return AgentBotDto.FromEntity(entity);
    }

    public async Task<bool> DeleteAsync(
        int agentBotId,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.AgentBots
            .FirstOrDefaultAsync(x => x.AgentBotId == agentBotId, cancellationToken);

        if (entity is null)
        {
            return false;
        }

        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static void ValidateCreateOrUpdate(string name, string outgoingUrl, string botType)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre del bot es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(outgoingUrl))
        {
            throw new ArgumentException("El outgoingUrl es obligatorio.");
        }

        if (!Uri.TryCreate(outgoingUrl, UriKind.Absolute, out _))
        {
            throw new ArgumentException("El outgoingUrl no tiene un formato válido.");
        }

        if (string.IsNullOrWhiteSpace(botType))
        {
            throw new ArgumentException("El botType es obligatorio.");
        }
    }

    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes);
    }

    private static string? NormalizeBotConfig(string? botConfig)
    {
        return string.IsNullOrWhiteSpace(botConfig) ? null : botConfig;
    }
}

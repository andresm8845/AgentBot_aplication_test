using AgentBotDemo.Data;
using AgentBotDemo.DTOs;
using AgentBotDemo.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgentBotDemo.Services;

public class AgentBotInboxService(AppDbContext dbContext)
{
    public async Task<AgentBotInboxDto?> GetByInboxAsync(
        int inboxId,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.AgentBotInboxes
            .Include(x => x.AgentBot)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.InboxId == inboxId, cancellationToken);

        return entity is null ? null : AgentBotInboxDto.FromEntity(entity);
    }

    public async Task<AgentBotInboxDto> AssignAsync(
        int inboxId,
        AssignAgentBotToInboxDto input,
        CancellationToken cancellationToken = default)
    {
        var bot = await dbContext.AgentBots
            .FirstOrDefaultAsync(x => x.AgentBotId == input.AgentBotId, cancellationToken);

        if (bot is null)
        {
            throw new ArgumentException("Agent bot not found.");
        }

        if (!bot.IsActive)
        {
            throw new ArgumentException("No se puede asignar un bot inactivo.");
        }

        var existing = await dbContext.AgentBotInboxes
            .FirstOrDefaultAsync(x => x.InboxId == inboxId, cancellationToken);

        if (existing is null)
        {
            existing = new AgentBotInbox
            {
                InboxId = inboxId,
                AgentBotId = input.AgentBotId,
                CreatedAt = DateTime.UtcNow
            };

            await dbContext.AgentBotInboxes.AddAsync(existing, cancellationToken);
        }
        else
        {
            existing.AgentBotId = input.AgentBotId;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await dbContext.Entry(existing)
            .Reference(x => x.AgentBot)
            .LoadAsync(cancellationToken);

        return AgentBotInboxDto.FromEntity(existing);
    }

    public async Task<bool> RemoveAsync(
        int inboxId,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.AgentBotInboxes
            .FirstOrDefaultAsync(x => x.InboxId == inboxId, cancellationToken);

        if (existing is null)
        {
            return false;
        }

        dbContext.AgentBotInboxes.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }
}

using AgentBotDemo.Data;
using AgentBotDemo.DTOs;
using AgentBotDemo.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgentBotDemo.Services;

public class MessageSimulationService(
    AppDbContext dbContext,
    AgentBotWebhookService webhookService)
{
    public async Task<MessageSimulationResultDto> CreateIncomingMessageAsync(
        int inboxId,
        IncomingMessageDto input,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(input.Content))
        {
            throw new ArgumentException("El contenido del mensaje es obligatorio.");
        }

        var message = new MessageLog
        {
            InboxId = inboxId,
            ConversationId = input.ConversationId,
            Content = input.Content.Trim(),
            MessageType = "incoming",
            CreatedAt = DateTime.UtcNow
        };

        await dbContext.MessageLogs.AddAsync(message, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var assignment = await dbContext.AgentBotInboxes
            .Include(x => x.AgentBot)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.InboxId == inboxId, cancellationToken);

        if (assignment?.AgentBot is null)
        {
            return new MessageSimulationResultDto
            {
                Success = true,
                Status = "message_saved_no_agent_bot_assigned",
                InboxId = inboxId,
                ConversationId = input.ConversationId,
                IncomingMessage = input.Content
            };
        }

        if (!assignment.AgentBot.IsActive)
        {
            return new MessageSimulationResultDto
            {
                Success = true,
                Status = "message_saved_agent_bot_inactive",
                InboxId = inboxId,
                ConversationId = input.ConversationId,
                IncomingMessage = input.Content,
                WebhookUrl = assignment.AgentBot.OutgoingUrl
            };
        }

        var payload = new
        {
            @event = "message_created",
            inbox = new
            {
                id = inboxId
            },
            conversation = new
            {
                id = input.ConversationId
            },
            message = new
            {
                id = message.MessageLogId,
                content = input.Content.Trim(),
                message_type = "incoming"
            },
            agent_bot = new
            {
                id = assignment.AgentBot.AgentBotId,
                name = assignment.AgentBot.Name
            }
        };

        var webhookResponse = await webhookService.SendAsync(
            assignment.AgentBot.OutgoingUrl,
            assignment.AgentBot.Secret,
            payload,
            cancellationToken);

        return new MessageSimulationResultDto
        {
            Success = true,
            Status = "message_saved_and_webhook_dispatched",
            InboxId = inboxId,
            ConversationId = input.ConversationId,
            IncomingMessage = input.Content,
            WebhookUrl = assignment.AgentBot.OutgoingUrl,
            WebhookRawResponse = webhookResponse
        };
    }
}

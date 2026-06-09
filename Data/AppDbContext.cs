using AgentBotDemo.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgentBotDemo.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AgentBot> AgentBots => Set<AgentBot>();
    public DbSet<AgentBotInbox> AgentBotInboxes => Set<AgentBotInbox>();
    public DbSet<MessageLog> MessageLogs => Set<MessageLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AgentBot>(entity =>
        {
            entity.ToTable("AgentBots");
            entity.HasKey(x => x.AgentBotId);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.OutgoingUrl).IsRequired().HasMaxLength(2000);
            entity.Property(x => x.BotType).IsRequired().HasMaxLength(50);
            entity.Property(x => x.AccessToken).IsRequired().HasMaxLength(300);
            entity.Property(x => x.Secret).IsRequired().HasMaxLength(300);
            entity.Property(x => x.AvatarUrl).HasMaxLength(2000);
            entity.Property(x => x.BotConfig).HasColumnType("jsonb");
            entity.Property(x => x.CreatedAt).IsRequired();
            entity.HasIndex(x => x.Name);
        });

        modelBuilder.Entity<AgentBotInbox>(entity =>
        {
            entity.ToTable("AgentBotInboxes");
            entity.HasKey(x => x.AgentBotInboxId);
            entity.HasIndex(x => x.InboxId).IsUnique();

            entity.HasOne(x => x.AgentBot)
                .WithMany(x => x.InboxAssignments)
                .HasForeignKey(x => x.AgentBotId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MessageLog>(entity =>
        {
            entity.ToTable("MessageLogs");
            entity.HasKey(x => x.MessageLogId);
            entity.Property(x => x.Content).IsRequired();
            entity.Property(x => x.MessageType).IsRequired().HasMaxLength(50);
            entity.Property(x => x.CreatedAt).IsRequired();
        });
    }
}

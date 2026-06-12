using AgentBotDemo.Data;
using AgentBotDemo.Options;
using AgentBotDemo.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(connectionString);
});

builder.Services.Configure<GeminiOptions>(builder.Configuration.GetSection("Gemini"));

builder.Services.AddScoped<AgentBotService>();
builder.Services.AddScoped<AgentBotInboxService>();
builder.Services.AddScoped<MessageSimulationService>();
builder.Services.AddHttpClient();
builder.Services.AddHttpClient<AgentBotWebhookService>();

builder.Services.AddHttpClient<GeminiChatService>((serviceProvider, client) =>
{
    var options = serviceProvider
        .GetRequiredService<Microsoft.Extensions.Options.IOptions<GeminiOptions>>()
        .Value;

    if (!string.IsNullOrWhiteSpace(options.BaseUrl))
    {
        client.BaseAddress = new Uri(options.BaseUrl);
    }
});

var app = builder.Build();

var autoCreateDatabase = app.Configuration.GetValue("AUTO_CREATE_DATABASE", true);

if (autoCreateDatabase)
{
    await CreateDatabaseWithRetryAsync(app.Services);
}

app.MapControllers();

app.MapGet("/", () => new
{
    name = "AgentBotDemo",
    description = "Demo independiente tipo Chatwoot Agent Bot + AgentBotInbox + Webhook + Gemini + PostgreSQL + Docker",
    endpoints = new[]
    {
        "POST /api/agent-bots",
        "GET /api/agent-bots",
        "GET /api/agent-bots/{agentBotId}",
        "PUT /api/agent-bots/{agentBotId}",
        "DELETE /api/agent-bots/{agentBotId}",
        "POST /api/inboxes/{inboxId}/agent-bot",
        "GET /api/inboxes/{inboxId}/agent-bot",
        "DELETE /api/inboxes/{inboxId}/agent-bot",
        "POST /api/inboxes/{inboxId}/messages",
        "POST /api/agent-bot-webhook/gemini"
    },
    docker_note = "Si corres con Docker, para el outgoingUrl usa http://localhost:8080/api/agent-bot-webhook/gemini porque la llamada sale desde el contenedor API."
});

app.Run();

static async Task CreateDatabaseWithRetryAsync(IServiceProvider services)
{
    const int maxAttempts = 15;

    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
            return;
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            Console.WriteLine($"Database not ready yet. Attempt {attempt}/{maxAttempts}. Error: {ex.Message}");
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }
}

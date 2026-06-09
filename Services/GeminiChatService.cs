using System.Net.Http.Json;
using System.Text.Json;
using AgentBotDemo.Options;
using Microsoft.Extensions.Options;

namespace AgentBotDemo.Services;

public class GeminiChatService(
    HttpClient httpClient,
    IOptions<GeminiOptions> options)
{
    private readonly GeminiOptions _options = options.Value;

    public async Task<string> GenerateReplyAsync(
        string userMessage,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            return "No hay API Key configurada para Gemini.";
        }

        if (string.IsNullOrWhiteSpace(_options.Model))
        {
            return "No hay modelo configurado para Gemini.";
        }

        var requestBody = new
        {
            systemInstruction = new
            {
                parts = new[]
                {
                    new
                    {
                        text = "Eres un asistente de soporte. Responde en español, claro, breve y útil."
                    }
                }
            },
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[]
                    {
                        new
                        {
                            text = userMessage
                        }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.3,
                maxOutputTokens = 300
            }
        };

        var url = $"v1beta/models/{_options.Model}:generateContent";

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(requestBody)
        };

        request.Headers.Add("x-goog-api-key", _options.ApiKey);

        var response = await httpClient.SendAsync(request, cancellationToken);
        var rawResponse = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return $"Error llamando a Gemini: {(int)response.StatusCode} - {rawResponse}";
        }

        using var json = JsonDocument.Parse(rawResponse);

        if (!json.RootElement.TryGetProperty("candidates", out var candidates) ||
            candidates.GetArrayLength() == 0)
        {
            return "Gemini no devolvió candidatos de respuesta.";
        }

        var candidate = candidates[0];

        if (!candidate.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.GetArrayLength() == 0)
        {
            return "Gemini no devolvió texto de respuesta.";
        }

        var texts = parts.EnumerateArray()
            .Where(part => part.TryGetProperty("text", out _))
            .Select(part => part.GetProperty("text").GetString())
            .Where(text => !string.IsNullOrWhiteSpace(text));

        var result = string.Join("\n", texts);

        return string.IsNullOrWhiteSpace(result)
            ? "No pude generar una respuesta en este momento."
            : result;
    }
}

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AgentBotDemo.Services;

public class AgentBotWebhookService(HttpClient httpClient)
{
    public async Task<string> SendAsync(
        string outgoingUrl,
        string secret,
        object payload,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(outgoingUrl))
        {
            throw new ArgumentException("El outgoingUrl es obligatorio.");
        }

        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var deliveryId = Guid.NewGuid().ToString();
        var signature = GenerateSignature(secret, timestamp, json);

        using var request = new HttpRequestMessage(HttpMethod.Post, outgoingUrl)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        request.Headers.Add("X-Chatwoot-Delivery", deliveryId);
        request.Headers.Add("X-Chatwoot-Timestamp", timestamp);
        request.Headers.Add("X-Chatwoot-Signature", $"sha256={signature}");

        var response = await httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Webhook failed with status {(int)response.StatusCode}: {responseBody}");
        }

        return responseBody;
    }

    private static string GenerateSignature(string secret, string timestamp, string body)
    {
        var signedPayload = $"{timestamp}.{body}";

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));

        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenWAMessagesApiNet.Application.Interfaces;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Infrastructure.Providers;

public class OpenWAWhatsAppProvider : IWhatsAppProvider
{
    private readonly HttpClient _httpClient;
    private readonly IOpenWASessionService _sessionService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OpenWAWhatsAppProvider> _logger;

    public OpenWAWhatsAppProvider(HttpClient httpClient, IOpenWASessionService sessionService, IConfiguration configuration, ILogger<OpenWAWhatsAppProvider> logger)
    {
        _httpClient = httpClient;
        _sessionService = sessionService;
        _configuration = configuration;
        _logger = logger;
    }

    public string Name => "OpenWA";

    public async Task<WhatsAppMessageResult> SendTextAsync(string to, string body)
    {
        try
        {
            var settings = _configuration.GetSection("WhatsAppProviders:OpenWA");
            var baseUrl = settings["BaseUrl"] ?? "http://localhost:2785/api";
            var apiKey = settings["ApiKey"] ?? string.Empty;
            var sessionId = settings["SessionId"] ?? string.Empty;

            var chatId = FormatChatId(to);
            var request = new SendTextRequest
            {
                ChatId = chatId,
                Text = body
            };

            // Resolve session name to UUID and ensure engine is running
            var sessionUuid = await _sessionService.EnsureSessionActiveAsync(sessionId);
            var resolvedSessionId = sessionUuid ?? sessionId;

            _httpClient.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            _httpClient.DefaultRequestHeaders.Remove("X-API-Key");
            _httpClient.DefaultRequestHeaders.Add("X-API-Key", apiKey);

            var response = await _httpClient.PostAsJsonAsync(
                $"sessions/{resolvedSessionId}/messages/send-text", request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<OpenWAResponse>();
                if (!string.IsNullOrEmpty(result?.MessageId))
                {
                    return new WhatsAppMessageResult
                    {
                        Success = true,
                        MessageId = result.MessageId
                    };
                }

                return new WhatsAppMessageResult
                {
                    Success = false,
                    ErrorMessage = "OpenWA returned empty messageId"
                };
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            return new WhatsAppMessageResult
            {
                Success = false,
                ErrorMessage = $"OpenWA API error ({response.StatusCode}): {errorContent}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending WhatsApp message via OpenWA");
            return new WhatsAppMessageResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    private static string FormatChatId(string to)
    {
        var cleaned = to.Replace("+", "").Replace("-", "").Replace(" ", "")
            .Replace("(", "").Replace(")", "");

        if (cleaned.Contains("@"))
            return cleaned;

        return $"{cleaned}@c.us";
    }
}

public class SendTextRequest
{
    [JsonPropertyName("chatId")]
    public string ChatId { get; set; } = string.Empty;

    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}

public class OpenWAResponse
{
    [JsonPropertyName("messageId")]
    public string? MessageId { get; set; }

    [JsonPropertyName("timestamp")]
    public long? Timestamp { get; set; }
}

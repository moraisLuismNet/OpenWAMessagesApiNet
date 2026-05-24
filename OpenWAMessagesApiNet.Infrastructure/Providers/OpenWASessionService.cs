using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenWAMessagesApiNet.Application.Interfaces;

namespace OpenWAMessagesApiNet.Infrastructure.Providers;

public class OpenWASessionService : IOpenWASessionService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OpenWASessionService> _logger;

    public OpenWASessionService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<OpenWASessionService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<OpenWASessionResult> CreateSessionAsync(string name)
    {
        using var httpClient = _httpClientFactory.CreateClient();
        try
        {
            var settings = _configuration.GetSection("WhatsAppProviders:OpenWA");
            var baseUrl = settings["BaseUrl"] ?? "http://localhost:2785/api";
            var apiKey = settings["ApiKey"] ?? string.Empty;

            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-API-Key", apiKey);
            var apiBase = baseUrl.TrimEnd('/');

            // Sanitize session name (OpenWA rejects underscores)
            var safeName = SanitizeSessionName(name);
            _logger.LogInformation("Creating OpenWA session: original={Name}, safe={SafeName}", name, safeName);

            // Create session
            var bodyJson = JsonSerializer.Serialize(new { name = safeName });
            var createResponse = await httpClient.PostAsync($"{apiBase}/sessions",
                new StringContent(bodyJson, System.Text.Encoding.UTF8, "application/json"));

            if (!createResponse.IsSuccessStatusCode)
            {
                var errorBody = await createResponse.Content.ReadAsStringAsync();
                _logger.LogError("OpenWA create session failed: {Error}", errorBody);
                return new OpenWASessionResult
                {
                    Success = false,
                    ErrorMessage = $"OpenWA create session error ({createResponse.StatusCode}): {errorBody}"
                };
            }

            var session = await createResponse.Content.ReadFromJsonAsync<SessionDto>();
            if (session == null)
            {
                return new OpenWASessionResult
                {
                    Success = false,
                    ErrorMessage = "OpenWA returned null session after creation"
                };
            }

            _logger.LogInformation("Session created: Id={Id}, Status={Status}", session.Id, session.Status);

            // Start session
            var startResponse = await httpClient.PostAsync($"{apiBase}/sessions/{session.Id}/start", null);
            if (!startResponse.IsSuccessStatusCode)
            {
                _logger.LogWarning("Start session returned {Status}", startResponse.StatusCode);
            }

            // Poll for QR
            for (var attempt = 0; attempt < 15; attempt++)
            {
                await Task.Delay(1000);

                var qrResponse = await httpClient.GetAsync($"{apiBase}/sessions/{session.Id}/qr");
                if (!qrResponse.IsSuccessStatusCode) continue;

                var qrBody = await qrResponse.Content.ReadAsStringAsync();
                var qrResult = JsonSerializer.Deserialize<QrResponse>(qrBody);
                if (qrResult == null || string.IsNullOrWhiteSpace(qrResult.QrCode)) continue;

                _logger.LogInformation("QR obtained for session {SessionId}", session.Id);
                return new OpenWASessionResult
                {
                    Success = true,
                    SessionId = session.Id,
                    QrCode = qrResult.QrCode,
                    QrImage = qrResult.QrCode
                };
            }

            _logger.LogWarning("Session {SessionId} created but QR not available after polling", session.Id);
            return new OpenWASessionResult
            {
                Success = true,
                SessionId = session.Id,
                QrCode = null,
                QrImage = null
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating OpenWA session");
            return new OpenWASessionResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<string?> EnsureSessionActiveAsync(string sessionName)
    {
        using var httpClient = _httpClientFactory.CreateClient();
        try
        {
            var settings = _configuration.GetSection("WhatsAppProviders:OpenWA");
            var baseUrl = settings["BaseUrl"] ?? "http://localhost:2785/api";
            var apiKey = settings["ApiKey"] ?? string.Empty;
            var apiBase = baseUrl.TrimEnd('/');

            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-API-Key", apiKey);

            // First try to find the session by name
            var listResponse = await httpClient.GetAsync($"{apiBase}/sessions");
            if (!listResponse.IsSuccessStatusCode) return null;

            var sessionsJson = await listResponse.Content.ReadAsStringAsync();
            var sessions = JsonSerializer.Deserialize<List<SessionDto>>(sessionsJson);
            var existingSession = sessions?.FirstOrDefault(s => s.Name == sessionName);

            if (existingSession != null)
            {
                if (existingSession.Status == "ready")
                    return existingSession.Id;

                _logger.LogInformation("Session '{Name}' found with status '{Status}', UUID={Id}",
                    sessionName, existingSession.Status, existingSession.Id);

                var startResponse = await httpClient.PostAsync($"{apiBase}/sessions/{existingSession.Id}/start", null);
                if (startResponse.IsSuccessStatusCode)
                    return existingSession.Id;

                _logger.LogWarning("Start session returned {Status}, deleting stuck session '{Name}' and recreating...",
                    startResponse.StatusCode, sessionName);

                await httpClient.DeleteAsync($"{apiBase}/sessions/{existingSession.Id}");
            }

            // Session doesn't exist, create it
            _logger.LogInformation("Session '{Name}' not found, creating...", sessionName);

            var safeName = SanitizeSessionName(sessionName);
            var bodyJson = JsonSerializer.Serialize(new { name = safeName });
            var createResponse = await httpClient.PostAsync($"{apiBase}/sessions",
                new StringContent(bodyJson, System.Text.Encoding.UTF8, "application/json"));

            if (!createResponse.IsSuccessStatusCode)
            {
                _logger.LogError("Failed to create session '{Name}': {Status}", sessionName, createResponse.StatusCode);
                return null;
            }

            var session = await createResponse.Content.ReadFromJsonAsync<SessionDto>();
            if (session == null) return null;

            _logger.LogInformation("Session '{Name}' created: UUID={Id}", sessionName, session.Id);

            await httpClient.PostAsync($"{apiBase}/sessions/{session.Id}/start", null);

            return session.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ensuring session '{SessionName}' is active", sessionName);
            return null;
        }
    }

    public async Task<SessionStatus?> GetSessionStatusAsync(string sessionName)
    {
        using var httpClient = _httpClientFactory.CreateClient();
        try
        {
            var settings = _configuration.GetSection("WhatsAppProviders:OpenWA");
            var baseUrl = settings["BaseUrl"] ?? "http://localhost:2785/api";
            var apiKey = settings["ApiKey"] ?? string.Empty;
            var apiBase = baseUrl.TrimEnd('/');

            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-API-Key", apiKey);

            var listResponse = await httpClient.GetAsync($"{apiBase}/sessions");
            if (!listResponse.IsSuccessStatusCode) return null;

            var sessionsJson = await listResponse.Content.ReadAsStringAsync();
            var sessions = JsonSerializer.Deserialize<List<SessionDto>>(sessionsJson);
            var match = sessions?.FirstOrDefault(s => s.Name == sessionName);
            if (match == null) return null;

            return new SessionStatus
            {
                Id = match.Id,
                Name = match.Name,
                Status = match.Status
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting session status for {SessionName}", sessionName);
            return null;
        }
    }

    public async Task<byte[]?> GetQrImageAsync(string sessionId)
    {
        using var httpClient = _httpClientFactory.CreateClient();
        try
        {
            var settings = _configuration.GetSection("WhatsAppProviders:OpenWA");
            var baseUrl = settings["BaseUrl"] ?? "http://localhost:2785/api";
            var apiKey = settings["ApiKey"] ?? string.Empty;
            var apiBase = baseUrl.TrimEnd('/');

            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-API-Key", apiKey);

            // If sessionId is a name (like "mi-sesion"), resolve to UUID
            var resolvedId = await ResolveSessionIdAsync(httpClient, apiBase, sessionId) ?? sessionId;

            var qrResponse = await httpClient.GetAsync($"{apiBase}/sessions/{resolvedId}/qr");
            if (!qrResponse.IsSuccessStatusCode) return null;

            var qrBody = await qrResponse.Content.ReadAsStringAsync();
            var qrResult = JsonSerializer.Deserialize<QrResponse>(qrBody);
            if (qrResult?.QrCode == null) return null;

            // qrCode is a data URI: "data:image/png;base64,...."
            const string prefix = "data:image/png;base64,";
            if (!qrResult.QrCode.StartsWith(prefix)) return null;

            var base64Data = qrResult.QrCode[prefix.Length..];
            return Convert.FromBase64String(base64Data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching QR image for session {SessionId}", sessionId);
            return null;
        }
    }

    public async Task<object> DebugTestAsync()
    {
        try
        {
            var settings = _configuration.GetSection("WhatsAppProviders:OpenWA");
            var baseUrl = settings["BaseUrl"] ?? "http://localhost:2785/api";
            var apiKey = settings["ApiKey"] ?? string.Empty;

            using var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-API-Key", apiKey);
            var apiBase = baseUrl.TrimEnd('/');

            // Test 1: GET /sessions (list sessions)
            var getResponse = await httpClient.GetAsync($"{apiBase}/sessions");
            var getBody = await getResponse.Content.ReadAsStringAsync();
            var getResult = new { status = (int)getResponse.StatusCode, body = getBody?.Substring(0, Math.Min(200, getBody?.Length ?? 0)) };

            // Test 2: POST /sessions (create session)
            var safeName = SanitizeSessionName("debug_test_" + Guid.NewGuid().ToString("N")[..8]);
            var postBody = System.Text.Json.JsonSerializer.Serialize(new { name = safeName });
            var postResponse = await httpClient.PostAsync($"{apiBase}/sessions",
                new StringContent(postBody, System.Text.Encoding.UTF8, "application/json"));
            var postBodyResult = await postResponse.Content.ReadAsStringAsync();
            var postResult = new { status = (int)postResponse.StatusCode, body = postBodyResult?.Substring(0, Math.Min(200, postBodyResult?.Length ?? 0)) };

            return new
            {
                apiBase,
                apiKeyPreview = apiKey?.Substring(0, Math.Min(20, apiKey?.Length ?? 0)),
                getSessions = getResult,
                createSession = postResult
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message, stackTrace = ex.StackTrace };
        }
    }

    private static async Task<string?> ResolveSessionIdAsync(HttpClient httpClient, string apiBase, string sessionId)
    {
        var sessionsJson = await httpClient.GetStringAsync($"{apiBase}/sessions");
        var sessions = JsonSerializer.Deserialize<List<SessionDto>>(sessionsJson);
        var match = sessions?.FirstOrDefault(s =>
            s.Id == sessionId || s.Name == sessionId);
        return match?.Id;
    }

    private static string SanitizeSessionName(string name)
    {
        return name.Replace("_", "-");
    }
}

public class SessionDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}

public class QrResponse
{
    [JsonPropertyName("qrCode")]
    public string? QrCode { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}

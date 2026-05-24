namespace OpenWAMessagesApiNet.Application.Interfaces;

public class OpenWASessionResult
{
    public bool Success { get; set; }
    public string? SessionId { get; set; }
    public string? QrCode { get; set; }
    public string? QrImage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class SessionStatus
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public string? Status { get; set; }
    public string? Phone { get; set; }
}

public interface IOpenWASessionService
{
    Task<OpenWASessionResult> CreateSessionAsync(string name);
    Task<byte[]?> GetQrImageAsync(string sessionId);
    Task<string?> EnsureSessionActiveAsync(string sessionId);
    Task<SessionStatus?> GetSessionStatusAsync(string sessionName);
    Task<object> DebugTestAsync();
}

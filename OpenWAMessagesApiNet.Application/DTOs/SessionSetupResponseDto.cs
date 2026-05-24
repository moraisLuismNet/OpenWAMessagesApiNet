namespace OpenWAMessagesApiNet.Application.DTOs;

public class SessionSetupResponseDto
{
    public string SessionId { get; set; } = string.Empty;
    public string? QrCode { get; set; }
    public string? QrImage { get; set; }
    public string? QrImageUrl { get; set; }
    public string Status { get; set; } = string.Empty;
}

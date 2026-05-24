using OpenWAMessagesApiNet.Application.DTOs.Auth;

namespace OpenWAMessagesApiNet.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> LoginAsync(LoginDto loginDto);
    Task<AuthResponseDto> RegisterAsync(RegisterDto registerDto);
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenWAMessagesApiNet.Application.DTOs.Auth;
using OpenWAMessagesApiNet.Application.Interfaces;
using Swashbuckle.AspNetCore.Annotations;

namespace OpenWAMessagesApiNet.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IOpenWASessionService _sessionService;

    public AuthController(IAuthService authService, IOpenWASessionService sessionService)
    {
        _authService = authService;
        _sessionService = sessionService;
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto loginDto)
    {
        var result = await _authService.LoginAsync(loginDto);
        return Ok(result);
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponseDto), 200)]
    [ProducesResponseType(400)]
    [SwaggerOperation(
        Summary = "Register a new user",
        Description = "Registers a new user in the system.")]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterDto registerDto)
    {
        var result = await _authService.RegisterAsync(registerDto);
        return Ok(result);
    }

    [HttpGet("qr/{sessionId}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(FileContentResult), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    [SwaggerOperation(
        Summary = "Get QR image for a WhatsApp session",
        Description = "Returns the QR image as PNG for scanning with WhatsApp")]
    public async Task<IActionResult> GetQrImage(string sessionId)
    {
        // Ensure that the session exists and is started in OpenWA
        var resolvedId = await _sessionService.EnsureSessionActiveAsync(sessionId);
        if (resolvedId == null)
            return StatusCode(500, new { error = "Failed to initialize or start session" });

        var status = await _sessionService.GetSessionStatusAsync(resolvedId);
        if (status != null && status.Status == "ready")
            return BadRequest(new { error = "Session is already linked. No QR needed.", status.Phone, status.Status });

        // Give OpenWA some time to generate the QR code if it has just started
        await Task.Delay(1500);

        var result = await _sessionService.GetQrImageAsync(resolvedId);
        if (result == null)
            return NotFound(new { error = "QR image not available yet. Try again shortly." });

        return File(result, "image/png");
    }
}

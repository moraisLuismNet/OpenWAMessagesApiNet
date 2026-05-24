using Microsoft.AspNetCore.Mvc;
using OpenWAMessagesApiNet.Application.Interfaces;
using Swashbuckle.AspNetCore.Annotations;

namespace OpenWAMessagesApiNet.Api.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly IOpenWASessionService _sessionService;

    public AdminController(IOpenWASessionService sessionService)
    {
        _sessionService = sessionService;
    }

    [HttpGet("session")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public async Task<ActionResult> GetSessionStatus()
    {
        var result = await _sessionService.DebugTestAsync();
        return Ok(result);
    }
}

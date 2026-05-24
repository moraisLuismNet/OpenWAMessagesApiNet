using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenWAMessagesApiNet.Application.DTOs.Common;
using OpenWAMessagesApiNet.Application.DTOs.Message;
using OpenWAMessagesApiNet.Application.Interfaces;

namespace OpenWAMessagesApiNet.Api.Controllers;

[ApiController]
[Route("api/messages")]
[Authorize]
public class MessagesController : ControllerBase
{
    private readonly IMessageService _messageService;

    public MessagesController(IMessageService messageService)
    {
        _messageService = messageService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PagedResultDto<MessageDto>>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _messageService.GetPagedAsync(page, pageSize);
        return Ok(result);
    }

    [HttpGet("my")]
    public async Task<ActionResult<IEnumerable<MessageDto>>> GetMyMessages()
    {
        var userEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var messages = await _messageService.GetByRecipientAsync(userEmail);
        return Ok(messages);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<MessageDto>> GetById(int id)
    {
        var message = await _messageService.GetByIdAsync(id);
        if (message == null)
            return NotFound();

        var userEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var userRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        if (message.UserId != userEmail && userRole != "Admin")
            return Forbid();

        return Ok(message);
    }

    [HttpPost]
    public async Task<ActionResult<MessageDto>> Create([FromBody] CreateMessageDto dto)
    {
        var userEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var result = await _messageService.CreateAsync(dto, userEmail);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id}/status")]
    [ApiExplorerSettings(IgnoreApi = true)]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MessageDto>> UpdateStatus(int id, [FromBody] UpdateMessageStatusDto dto)
    {
        var result = await _messageService.UpdateStatusAsync(id, dto);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        await _messageService.DeleteAsync(id);
        return NoContent();
    }
}

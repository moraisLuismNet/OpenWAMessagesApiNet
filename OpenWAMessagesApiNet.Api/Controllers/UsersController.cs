using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenWAMessagesApiNet.Application.DTOs.Common;
using OpenWAMessagesApiNet.Application.DTOs.User;
using OpenWAMessagesApiNet.Application.Interfaces;

namespace OpenWAMessagesApiNet.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<UserDto>>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _userService.GetPagedAsync(page, pageSize);
        return Ok(result);
    }

    [HttpGet("{email}")]
    public async Task<ActionResult<UserDto>> GetByEmail(string email)
    {
        var user = await _userService.GetByEmailAsync(email);
        if (user == null)
            return NotFound();
        return Ok(user);
    }

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserDto dto)
    {
        var result = await _userService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetByEmail), new { email = result.Email }, result);
    }

    [HttpPut("{email}")]
    public async Task<ActionResult<UserDto>> Update(string email, [FromBody] UpdateUserDto dto)
    {
        var result = await _userService.UpdateAsync(email, dto);
        return Ok(result);
    }

    [HttpDelete("{email}")]
    public async Task<IActionResult> Delete(string email)
    {
        await _userService.DeleteAsync(email);
        return NoContent();
    }
}

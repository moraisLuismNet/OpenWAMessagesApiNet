using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OpenWAMessagesApiNet.Api.Controllers;

[ApiController]
[Route("api/auditlogs")]
[Authorize(Roles = "Admin")]
[ApiExplorerSettings(IgnoreApi = true)]
public class AuditLogsController : ControllerBase
{
    private readonly Domain.Interfaces.IAuditLogRepository _auditLogRepository;

    public AuditLogsController(Domain.Interfaces.IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var logs = await _auditLogRepository.GetAllAsync();
        return Ok(logs);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var log = await _auditLogRepository.GetByIdAsync(id);
        if (log == null)
            return NotFound();
        return Ok(log);
    }

    [HttpGet("entity/{entityName}/{entityId}")]
    public async Task<IActionResult> GetByEntity(string entityName, string entityId)
    {
        var logs = await _auditLogRepository.GetByEntityAsync(entityName, entityId);
        return Ok(logs);
    }
}

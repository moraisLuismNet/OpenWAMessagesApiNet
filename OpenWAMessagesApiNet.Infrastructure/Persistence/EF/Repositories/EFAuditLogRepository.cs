using Microsoft.EntityFrameworkCore;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.EF.Repositories;

public class EFAuditLogRepository : IAuditLogRepository
{
    private readonly AppDbContext _context;

    public EFAuditLogRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AuditLog?> GetByIdAsync(Guid id)
        => await _context.AuditLogs.FindAsync(id);

    public async Task<IEnumerable<AuditLog>> GetAllAsync()
        => await _context.AuditLogs.OrderByDescending(a => a.ChangedAt).ToListAsync();

    public async Task<IEnumerable<AuditLog>> FindAsync(System.Linq.Expressions.Expression<Func<AuditLog, bool>> predicate)
        => await _context.AuditLogs.Where(predicate).OrderByDescending(a => a.ChangedAt).ToListAsync();

    public async Task AddAsync(AuditLog entity)
        => await _context.AuditLogs.AddAsync(entity);

    public void Update(AuditLog entity)
        => _context.AuditLogs.Update(entity);

    public void Delete(AuditLog entity)
        => _context.AuditLogs.Remove(entity);

    public async Task<int> SaveChangesAsync()
        => await _context.SaveChangesAsync();

    public async Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityName, string entityId)
        => await _context.AuditLogs
            .Where(a => a.EntityName == entityName && a.EntityId == entityId)
            .OrderByDescending(a => a.ChangedAt)
            .ToListAsync();

    public async Task<IEnumerable<AuditLog>> GetByUserAsync(string changedBy)
        => await _context.AuditLogs
            .Where(a => a.ChangedBy == changedBy)
            .OrderByDescending(a => a.ChangedAt)
            .ToListAsync();

    public async Task<IEnumerable<AuditLog>> GetByDateRangeAsync(DateTime from, DateTime to)
        => await _context.AuditLogs
            .Where(a => a.ChangedAt >= from && a.ChangedAt <= to)
            .OrderByDescending(a => a.ChangedAt)
            .ToListAsync();
}

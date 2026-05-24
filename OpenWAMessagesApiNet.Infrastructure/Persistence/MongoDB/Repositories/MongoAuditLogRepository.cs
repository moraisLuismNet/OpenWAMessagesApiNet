using MongoDB.Driver;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.MongoDB.Repositories;

public class MongoAuditLogRepository : IAuditLogRepository
{
    private readonly MongoDbContext _context;

    public MongoAuditLogRepository(MongoDbContext context)
    {
        _context = context;
    }

    public async Task<AuditLog?> GetByIdAsync(Guid id)
        => await _context.AuditLogs.Find(a => a.Id == id).FirstOrDefaultAsync();

    public async Task<IEnumerable<AuditLog>> GetAllAsync()
        => await _context.AuditLogs.Find(_ => true)
            .SortByDescending(a => a.ChangedAt)
            .ToListAsync();

    public async Task<IEnumerable<AuditLog>> FindAsync(System.Linq.Expressions.Expression<Func<AuditLog, bool>> predicate)
        => await _context.AuditLogs.Find(predicate)
            .SortByDescending(a => a.ChangedAt)
            .ToListAsync();

    public async Task AddAsync(AuditLog entity)
        => await _context.AuditLogs.InsertOneAsync(entity);

    public void Update(AuditLog entity)
    {
        var filter = Builders<AuditLog>.Filter.Eq(a => a.Id, entity.Id);
        _context.AuditLogs.ReplaceOne(filter, entity);
    }

    public void Delete(AuditLog entity)
    {
        var filter = Builders<AuditLog>.Filter.Eq(a => a.Id, entity.Id);
        _context.AuditLogs.DeleteOne(filter);
    }

    public Task<int> SaveChangesAsync()
        => Task.FromResult(1);

    public async Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityName, string entityId)
        => await _context.AuditLogs
            .Find(a => a.EntityName == entityName && a.EntityId == entityId)
            .SortByDescending(a => a.ChangedAt)
            .ToListAsync();

    public async Task<IEnumerable<AuditLog>> GetByUserAsync(string changedBy)
        => await _context.AuditLogs
            .Find(a => a.ChangedBy == changedBy)
            .SortByDescending(a => a.ChangedAt)
            .ToListAsync();

    public async Task<IEnumerable<AuditLog>> GetByDateRangeAsync(DateTime from, DateTime to)
        => await _context.AuditLogs
            .Find(a => a.ChangedAt >= from && a.ChangedAt <= to)
            .SortByDescending(a => a.ChangedAt)
            .ToListAsync();
}

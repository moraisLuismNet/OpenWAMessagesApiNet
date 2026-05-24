using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.MongoDB;

public class MongoUnitOfWork : IUnitOfWork
{
    private readonly MongoDbContext _context;
    private IUserRepository? _users;
    private IMessageRepository? _messages;
    private IAuditLogRepository? _auditLogs;

    public MongoUnitOfWork(MongoDbContext context)
    {
        _context = context;
    }

    public IUserRepository Users => _users ??= new Repositories.MongoUserRepository(_context);
    public IMessageRepository Messages => _messages ??= new Repositories.MongoMessageRepository(_context);
    public IAuditLogRepository AuditLogs => _auditLogs ??= new Repositories.MongoAuditLogRepository(_context);

    public Task<int> CompleteAsync()
        => Task.FromResult(1);

    public void Dispose()
        => GC.SuppressFinalize(this);
}

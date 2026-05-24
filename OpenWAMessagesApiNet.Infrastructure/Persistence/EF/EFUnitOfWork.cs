using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.EF;

public class EFUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private IUserRepository? _users;
    private IMessageRepository? _messages;
    private IAuditLogRepository? _auditLogs;

    public EFUnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public IUserRepository Users => _users ??= new Repositories.EFUserRepository(_context);
    public IMessageRepository Messages => _messages ??= new Repositories.EFMessageRepository(_context);
    public IAuditLogRepository AuditLogs => _auditLogs ??= new Repositories.EFAuditLogRepository(_context);

    public async Task<int> CompleteAsync()
        => await _context.SaveChangesAsync();

    public void Dispose()
        => _context.Dispose();
}

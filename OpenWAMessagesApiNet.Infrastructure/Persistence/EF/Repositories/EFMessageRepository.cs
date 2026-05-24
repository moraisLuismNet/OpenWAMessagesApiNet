using Microsoft.EntityFrameworkCore;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.EF.Repositories;

public class EFMessageRepository : IMessageRepository
{
    private readonly AppDbContext _context;

    public EFMessageRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Message?> GetByIdAsync(int id)
        => await _context.Messages.Include(m => m.User).FirstOrDefaultAsync(m => m.Id == id);

    public async Task<IEnumerable<Message>> GetAllAsync()
        => await _context.Messages.Include(m => m.User).OrderByDescending(m => m.CreatedAt).ToListAsync();

    public async Task<IEnumerable<Message>> FindAsync(System.Linq.Expressions.Expression<Func<Message, bool>> predicate)
        => await _context.Messages.Include(m => m.User).Where(predicate).ToListAsync();

    public async Task AddAsync(Message entity)
        => await _context.Messages.AddAsync(entity);

    public void Update(Message entity)
        => _context.Messages.Update(entity);

    public void Delete(Message entity)
        => _context.Messages.Remove(entity);

    public async Task<int> SaveChangesAsync()
        => await _context.SaveChangesAsync();

    public async Task<IEnumerable<Message>> GetByUserIdAsync(string userId)
        => await _context.Messages.Include(m => m.User)
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

    public async Task<IEnumerable<Message>> GetByStatusAsync(MessageStatus status)
        => await _context.Messages.Include(m => m.User)
            .Where(m => m.Status == status)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

    public async Task<int> GetPendingCountAsync()
        => await _context.Messages.CountAsync(m => m.Status == MessageStatus.Pending);
}

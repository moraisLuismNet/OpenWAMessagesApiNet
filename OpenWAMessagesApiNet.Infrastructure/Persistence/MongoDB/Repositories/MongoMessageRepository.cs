using MongoDB.Driver;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.MongoDB.Repositories;

public class MongoMessageRepository : IMessageRepository
{
    private readonly MongoDbContext _context;

    public MongoMessageRepository(MongoDbContext context)
    {
        _context = context;
    }

    public async Task<Message?> GetByIdAsync(int id)
        => await _context.Messages.Find(m => m.Id == id).FirstOrDefaultAsync();

    public async Task<IEnumerable<Message>> GetAllAsync()
        => await _context.Messages.Find(_ => true)
            .SortByDescending(m => m.CreatedAt)
            .ToListAsync();

    public async Task<IEnumerable<Message>> FindAsync(System.Linq.Expressions.Expression<Func<Message, bool>> predicate)
        => await _context.Messages.Find(predicate)
            .SortByDescending(m => m.CreatedAt)
            .ToListAsync();

    public async Task AddAsync(Message entity)
        => await _context.Messages.InsertOneAsync(entity);

    public void Update(Message entity)
    {
        var filter = Builders<Message>.Filter.Eq(m => m.Id, entity.Id);
        _context.Messages.ReplaceOne(filter, entity);
    }

    public void Delete(Message entity)
    {
        var filter = Builders<Message>.Filter.Eq(m => m.Id, entity.Id);
        _context.Messages.DeleteOne(filter);
    }

    public Task<int> SaveChangesAsync()
        => Task.FromResult(1);

    public async Task<IEnumerable<Message>> GetByUserIdAsync(string userId)
        => await _context.Messages.Find(m => m.UserId == userId)
            .SortByDescending(m => m.CreatedAt)
            .ToListAsync();

    public async Task<IEnumerable<Message>> GetByStatusAsync(MessageStatus status)
        => await _context.Messages.Find(m => m.Status == status)
            .SortByDescending(m => m.CreatedAt)
            .ToListAsync();

    public async Task<int> GetPendingCountAsync()
        => (int)await _context.Messages.CountDocumentsAsync(m => m.Status == MessageStatus.Pending);
}

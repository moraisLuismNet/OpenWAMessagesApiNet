using MongoDB.Driver;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.MongoDB.Repositories;

public class MongoUserRepository : IUserRepository
{
    private readonly MongoDbContext _context;

    public MongoUserRepository(MongoDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(string id)
        => await _context.Users.Find(u => u.Email == id).FirstOrDefaultAsync();

    public async Task<IEnumerable<User>> GetAllAsync()
        => await _context.Users.Find(_ => true).ToListAsync();

    public async Task<IEnumerable<User>> FindAsync(System.Linq.Expressions.Expression<Func<User, bool>> predicate)
        => await _context.Users.Find(predicate).ToListAsync();

    public async Task AddAsync(User entity)
        => await _context.Users.InsertOneAsync(entity);

    public void Update(User entity)
    {
        var filter = Builders<User>.Filter.Eq(u => u.Email, entity.Email);
        _context.Users.ReplaceOne(filter, entity);
    }

    public void Delete(User entity)
    {
        var filter = Builders<User>.Filter.Eq(u => u.Email, entity.Email);
        _context.Users.DeleteOne(filter);
    }

    public Task<int> SaveChangesAsync()
        => Task.FromResult(1);

    public async Task<User?> GetByEmailAsync(string email)
        => await _context.Users.Find(u => u.Email == email).FirstOrDefaultAsync();

    public async Task<bool> IsEmailUniqueAsync(string email)
        => !await _context.Users.Find(u => u.Email == email).AnyAsync();
}

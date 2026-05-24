using Microsoft.EntityFrameworkCore;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.EF.Repositories;

public class EFUserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public EFUserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(string id)
        => await _context.Users.FindAsync(id);

    public async Task<IEnumerable<User>> GetAllAsync()
        => await _context.Users.ToListAsync();

    public async Task<IEnumerable<User>> FindAsync(System.Linq.Expressions.Expression<Func<User, bool>> predicate)
        => await _context.Users.Where(predicate).ToListAsync();

    public async Task AddAsync(User entity)
        => await _context.Users.AddAsync(entity);

    public void Update(User entity)
        => _context.Users.Update(entity);

    public void Delete(User entity)
        => _context.Users.Remove(entity);

    public async Task<int> SaveChangesAsync()
        => await _context.SaveChangesAsync();

    public async Task<User?> GetByEmailAsync(string email)
        => await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

    public async Task<bool> IsEmailUniqueAsync(string email)
        => !await _context.Users.AnyAsync(u => u.Email == email);
}

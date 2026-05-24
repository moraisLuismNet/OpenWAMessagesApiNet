using OpenWAMessagesApiNet.Domain.Entities;

namespace OpenWAMessagesApiNet.Domain.Interfaces;

public interface IUserRepository : IRepository<User, string>
{
    Task<User?> GetByEmailAsync(string email);
    Task<bool> IsEmailUniqueAsync(string email);
}

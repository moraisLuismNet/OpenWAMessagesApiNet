using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;

namespace OpenWAMessagesApiNet.Domain.Interfaces;

public interface IMessageRepository : IRepository<Message, int>
{
    Task<IEnumerable<Message>> GetByUserIdAsync(string userId);
    Task<IEnumerable<Message>> GetByStatusAsync(MessageStatus status);
    Task<int> GetPendingCountAsync();
}

using OpenWAMessagesApiNet.Application.DTOs.Common;
using OpenWAMessagesApiNet.Application.DTOs.Message;

namespace OpenWAMessagesApiNet.Application.Interfaces;

public interface IMessageService
{
    Task<MessageDto?> GetByIdAsync(int id);
    Task<IEnumerable<MessageDto>> GetAllAsync();
    Task<MessageDto> CreateAsync(CreateMessageDto dto, string userEmail);
    Task<MessageDto> UpdateStatusAsync(int id, UpdateMessageStatusDto dto);
    Task DeleteAsync(int id);
    Task<IEnumerable<MessageDto>> GetByUserIdAsync(string userId);
    Task<IEnumerable<MessageDto>> GetByRecipientAsync(string recipient);
    Task<PagedResultDto<MessageDto>> GetPagedAsync(int page, int pageSize);
}

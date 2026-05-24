using AutoMapper;
using OpenWAMessagesApiNet.Application.DTOs.Common;
using OpenWAMessagesApiNet.Application.DTOs.Message;
using OpenWAMessagesApiNet.Application.Interfaces;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Application.Services;

public class MessageService : IMessageService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IEnumerable<IWhatsAppProvider> _providers;

    public MessageService(IUnitOfWork unitOfWork, IMapper mapper, IEnumerable<IWhatsAppProvider> providers)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _providers = providers;
    }

    public async Task<MessageDto?> GetByIdAsync(int id)
    {
        var message = await _unitOfWork.Messages.GetByIdAsync(id);
        return message is null ? null : _mapper.Map<MessageDto>(message);
    }

    public async Task<IEnumerable<MessageDto>> GetAllAsync()
    {
        var messages = await _unitOfWork.Messages.GetAllAsync();
        return _mapper.Map<IEnumerable<MessageDto>>(messages);
    }

    public async Task<MessageDto> CreateAsync(CreateMessageDto dto, string userEmail)
    {
        var to = dto.To;
        if (to.Contains('@'))
        {
            var user = await _unitOfWork.Users.GetByEmailAsync(to);
            to = user?.PhoneNumber ?? to;
        }

        var finalBody = $"*OpenWAMessagesApiNet Admin*\n{dto.Body}";

        var message = new Message
        {
            UserId = userEmail,
            To = to,
            Body = finalBody,
            Status = MessageStatus.Pending,
            CreatedBy = userEmail
        };

        await _unitOfWork.Messages.AddAsync(message);
        await _unitOfWork.CompleteAsync();

        var provider = _providers.FirstOrDefault();
        if (provider != null)
        {
            var result = await provider.SendTextAsync(to, finalBody);
            message.Status = result.Success ? MessageStatus.Sent : MessageStatus.Failed;
            message.SentAt = result.Success ? DateTime.UtcNow : null;
            message.ErrorMessage = result.ErrorMessage;
            await _unitOfWork.CompleteAsync();
        }

        return _mapper.Map<MessageDto>(message);
    }

    public async Task<MessageDto> UpdateStatusAsync(int id, UpdateMessageStatusDto dto)
    {
        var message = await _unitOfWork.Messages.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Message with id {id} not found");

        message.Status = Enum.Parse<MessageStatus>(dto.Status);
        message.ErrorMessage = dto.ErrorMessage;

        if (dto.Status == "Sent")
            message.SentAt = DateTime.UtcNow;

        _unitOfWork.Messages.Update(message);
        await _unitOfWork.CompleteAsync();

        return _mapper.Map<MessageDto>(message);
    }

    public async Task DeleteAsync(int id)
    {
        var message = await _unitOfWork.Messages.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Message with id {id} not found");

        _unitOfWork.Messages.Delete(message);
        await _unitOfWork.CompleteAsync();
    }

    public async Task<IEnumerable<MessageDto>> GetByUserIdAsync(string userId)
    {
        var messages = await _unitOfWork.Messages.GetByUserIdAsync(userId);
        return _mapper.Map<IEnumerable<MessageDto>>(messages);
    }

    public async Task<IEnumerable<MessageDto>> GetByRecipientAsync(string recipient)
    {
        var messages = await _unitOfWork.Messages.GetAllAsync();

        if (recipient.Contains('@'))
        {
            var user = await _unitOfWork.Users.GetByEmailAsync(recipient);
            var phone = user?.PhoneNumber;
            var filtered = messages.Where(m =>
                m.To == recipient || (phone != null && m.To == phone));
            return _mapper.Map<IEnumerable<MessageDto>>(filtered);
        }

        return _mapper.Map<IEnumerable<MessageDto>>(messages.Where(m => m.To == recipient));
    }

    public async Task<PagedResultDto<MessageDto>> GetPagedAsync(int page, int pageSize)
    {
        var messages = await _unitOfWork.Messages.GetAllAsync();
        var items = messages
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResultDto<MessageDto>
        {
            Items = _mapper.Map<IEnumerable<MessageDto>>(items),
            TotalCount = messages.Count(),
            Page = page,
            PageSize = pageSize
        };
    }
}

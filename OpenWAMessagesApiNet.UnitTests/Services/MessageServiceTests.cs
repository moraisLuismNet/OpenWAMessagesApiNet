using AutoMapper;
using FluentAssertions;
using Moq;
using OpenWAMessagesApiNet.Application.DTOs.Message;
using OpenWAMessagesApiNet.Application.Services;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.UnitTests.Services;

public class MessageServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly List<IWhatsAppProvider> _providers;
    private readonly MessageService _messageService;

    public MessageServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _mapperMock = new Mock<IMapper>();
        _providers = [];
        _messageService = new MessageService(_unitOfWorkMock.Object, _mapperMock.Object, _providers);
    }

    [Fact]
    public async Task CreateAsync_ShouldCreateMessage()
    {
        var dto = new CreateMessageDto { To = "1234567890", Body = "Hello" };
        var userEmail = "test@test.com";

        _unitOfWorkMock.Setup(x => x.Messages.AddAsync(It.IsAny<Message>())).Returns(Task.CompletedTask);
        _unitOfWorkMock.Setup(x => x.CompleteAsync()).ReturnsAsync(1);
        _mapperMock.Setup(x => x.Map<MessageDto>(It.IsAny<Message>()))
            .Returns(new MessageDto { Id = 1, To = "1234567890", Body = "Hello" });

        var result = await _messageService.CreateAsync(dto, userEmail);

        result.Should().NotBeNull();
        result.To.Should().Be("1234567890");
        result.Body.Should().Be("Hello");
    }

    [Fact]
    public async Task UpdateStatusAsync_ShouldUpdateStatus()
    {
        var message = new Message { Id = 1, Status = MessageStatus.Pending };
        var dto = new UpdateMessageStatusDto { Status = "Sent" };

        _unitOfWorkMock.Setup(x => x.Messages.GetByIdAsync(1)).ReturnsAsync(message);
        _unitOfWorkMock.Setup(x => x.CompleteAsync()).ReturnsAsync(1);
        _mapperMock.Setup(x => x.Map<MessageDto>(It.IsAny<Message>()))
            .Returns(new MessageDto { Id = 1, Status = "Sent" });

        var result = await _messageService.UpdateStatusAsync(1, dto);

        result.Should().NotBeNull();
        result.Status.Should().Be("Sent");
    }
}

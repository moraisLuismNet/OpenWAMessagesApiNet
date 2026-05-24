using AutoMapper;
using FluentAssertions;
using Moq;
using OpenWAMessagesApiNet.Application.DTOs.User;
using OpenWAMessagesApiNet.Application.Services;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.UnitTests.Services;

public class UserServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly UserService _userService;

    public UserServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _mapperMock = new Mock<IMapper>();
        _userService = new UserService(_unitOfWorkMock.Object, _mapperMock.Object);
    }

    [Fact]
    public async Task GetByEmailAsync_ShouldReturnUserDto_WhenUserExists()
    {
        var user = new User { Email = "test@test.com", Name = "Test" };
        var userDto = new UserDto { Email = "test@test.com", Name = "Test" };

        _unitOfWorkMock.Setup(x => x.Users.GetByEmailAsync("test@test.com")).ReturnsAsync(user);
        _mapperMock.Setup(x => x.Map<UserDto>(user)).Returns(userDto);

        var result = await _userService.GetByEmailAsync("test@test.com");

        result.Should().NotBeNull();
        result!.Email.Should().Be("test@test.com");
    }

    [Fact]
    public async Task GetByEmailAsync_ShouldReturnNull_WhenUserDoesNotExist()
    {
        _unitOfWorkMock.Setup(x => x.Users.GetByEmailAsync("nonexistent@test.com")).ReturnsAsync((User?)null);

        var result = await _userService.GetByEmailAsync("nonexistent@test.com");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllUsers()
    {
        var users = new List<User>
        {
            new() { Email = "test1@test.com", Name = "Test1" },
            new() { Email = "test2@test.com", Name = "Test2" }
        };

        _unitOfWorkMock.Setup(x => x.Users.GetAllAsync()).ReturnsAsync(users);
        _mapperMock.Setup(x => x.Map<IEnumerable<UserDto>>(users))
            .Returns(users.Select(u => new UserDto { Email = u.Email, Name = u.Name }));

        var result = await _userService.GetAllAsync();

        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task CreateAsync_ShouldCreateUser()
    {
        var dto = new CreateUserDto { Name = "Test", Email = "test@test.com", Password = "123456" };
        var user = new User { Email = "test@test.com", Name = "Test" };

        _mapperMock.Setup(x => x.Map<User>(dto)).Returns(user);
        _unitOfWorkMock.Setup(x => x.Users.AddAsync(It.IsAny<User>())).Returns(Task.CompletedTask);
        _unitOfWorkMock.Setup(x => x.CompleteAsync()).ReturnsAsync(1);
        _mapperMock.Setup(x => x.Map<UserDto>(It.IsAny<User>()))
            .Returns(new UserDto { Email = "test@test.com", Name = "Test" });

        var result = await _userService.CreateAsync(dto);

        result.Should().NotBeNull();
        result.Email.Should().Be("test@test.com");
    }

    [Fact]
    public async Task DeleteAsync_ShouldThrowKeyNotFoundException_WhenUserDoesNotExist()
    {
        _unitOfWorkMock.Setup(x => x.Users.GetByEmailAsync("nonexistent@test.com")).ReturnsAsync((User?)null);

        await FluentActions.Invoking(() => _userService.DeleteAsync("nonexistent@test.com"))
            .Should().ThrowAsync<KeyNotFoundException>();
    }
}

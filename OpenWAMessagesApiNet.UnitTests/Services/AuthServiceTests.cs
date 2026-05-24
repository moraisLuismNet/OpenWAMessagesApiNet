using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using OpenWAMessagesApiNet.Application.DTOs.Auth;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;
using OpenWAMessagesApiNet.Application.Interfaces;
using OpenWAMessagesApiNet.Domain.Interfaces;
using OpenWAMessagesApiNet.Infrastructure.Auth;

namespace OpenWAMessagesApiNet.UnitTests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly IAuthService _authService;

    public AuthServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _mapperMock = new Mock<IMapper>();
        _configurationMock = new Mock<IConfiguration>();

        var jwtSection = new Mock<IConfigurationSection>();
        jwtSection.Setup(x => x["SecretKey"]).Returns("YourSuperSecretKeyThatIsAtLeast32CharactersLong!");
        jwtSection.Setup(x => x["Issuer"]).Returns("TestIssuer");
        jwtSection.Setup(x => x["Audience"]).Returns("TestAudience");
        jwtSection.Setup(x => x["ExpirationHours"]).Returns("8");
        _configurationMock.Setup(x => x.GetSection("JwtSettings")).Returns(jwtSection.Object);

        _authService = new AuthService(_unitOfWorkMock.Object, _mapperMock.Object, _configurationMock.Object);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnToken_WhenCredentialsAreValid()
    {
        var user = new User
        {
            Email = "test@test.com",
            Name = "Test",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
            Role = UserRole.Admin,
            IsActive = true
        };

        _unitOfWorkMock.Setup(x => x.Users.GetByEmailAsync("test@test.com")).ReturnsAsync(user);

        var result = await _authService.LoginAsync(new LoginDto { Email = "test@test.com", Password = "123456" });

        result.Should().NotBeNull();
        result.Email.Should().Be("test@test.com");
        result.Token.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowUnauthorizedAccessException_WhenPasswordIsInvalid()
    {
        var user = new User
        {
            Email = "test@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("correctpassword"),
            IsActive = true
        };

        _unitOfWorkMock.Setup(x => x.Users.GetByEmailAsync("test@test.com")).ReturnsAsync(user);

        await FluentActions.Invoking(() =>
            _authService.LoginAsync(new LoginDto { Email = "test@test.com", Password = "wrongpassword" }))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsInactive()
    {
        var user = new User
        {
            Email = "test@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
            IsActive = false
        };

        _unitOfWorkMock.Setup(x => x.Users.GetByEmailAsync("test@test.com")).ReturnsAsync(user);

        await FluentActions.Invoking(() =>
            _authService.LoginAsync(new LoginDto { Email = "test@test.com", Password = "123456" }))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }
}

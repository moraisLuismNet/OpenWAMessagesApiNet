using AutoMapper;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using OpenWAMessagesApiNet.Api.Controllers;
using OpenWAMessagesApiNet.Application.DTOs.Auth;
using OpenWAMessagesApiNet.Application.Interfaces;

namespace OpenWAMessagesApiNet.UnitTests.Controllers;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _authServiceMock;
    private readonly Mock<IOpenWASessionService> _sessionServiceMock;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _authServiceMock = new Mock<IAuthService>();
        _sessionServiceMock = new Mock<IOpenWASessionService>();
        _controller = new AuthController(_authServiceMock.Object, _sessionServiceMock.Object);
    }

    [Fact]
    public async Task Login_ShouldReturnOk_WhenCredentialsAreValid()
    {
        var dto = new LoginDto { Email = "test@test.com", Password = "123456" };
        var response = new AuthResponseDto { Token = "token", Email = "test@test.com", Name = "Test", Role = "Admin", ExpiresAt = DateTime.UtcNow.AddHours(1) };

        _authServiceMock.Setup(x => x.LoginAsync(dto)).ReturnsAsync(response);

        var result = await _controller.Login(dto);

        result.Result.Should().BeOfType<OkObjectResult>();
        var okResult = result.Result as OkObjectResult;
        okResult!.Value.Should().Be(response);
    }

    [Fact]
    public async Task Register_ShouldReturnOk()
    {
        var dto = new RegisterDto { Name = "Test", Email = "test@test.com", Password = "123456" };
        var response = new AuthResponseDto { Token = "token", Email = "test@test.com", Name = "Test", Role = "Operator", ExpiresAt = DateTime.UtcNow.AddHours(1) };

        _authServiceMock.Setup(x => x.RegisterAsync(dto)).ReturnsAsync(response);

        var result = await _controller.Register(dto);

        result.Result.Should().BeOfType<OkObjectResult>();
        var okResult = result.Result as OkObjectResult;
        okResult!.Value.Should().Be(response);
    }
}

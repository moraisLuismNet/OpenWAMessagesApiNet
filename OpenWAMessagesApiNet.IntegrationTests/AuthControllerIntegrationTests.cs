using System.Net.Http.Json;
using FluentAssertions;
using OpenWAMessagesApiNet.Application.DTOs.Auth;

namespace OpenWAMessagesApiNet.IntegrationTests;

public class AuthControllerIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthControllerIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_ShouldReturnOk()
    {
        var dto = new RegisterDto
        {
            Name = "Integration Test",
            Email = $"inttest_{Guid.NewGuid()}@test.com",
            Password = "123456"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/register", dto);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        result.Should().NotBeNull();
        result!.Token.Should().NotBeNullOrEmpty();
        result.Email.Should().Be(dto.Email);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnToken()
    {
        var email = $"logintest_{Guid.NewGuid()}@test.com";
        var password = "123456";

        await _client.PostAsJsonAsync("/api/auth/register", new RegisterDto
        {
            Name = "Login Test",
            Email = email,
            Password = password
        });

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginDto
        {
            Email = email,
            Password = password
        });

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        result.Should().NotBeNull();
        result!.Token.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ShouldReturnUnauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginDto
        {
            Email = "nonexistent@test.com",
            Password = "wrongpassword"
        });

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
    }
}

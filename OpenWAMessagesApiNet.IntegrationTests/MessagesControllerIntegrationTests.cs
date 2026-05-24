using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using OpenWAMessagesApiNet.Application.DTOs.Auth;
using OpenWAMessagesApiNet.Application.DTOs.Message;

namespace OpenWAMessagesApiNet.IntegrationTests;

public class MessagesControllerIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public MessagesControllerIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new LoginDto
        {
            Email = "luis@mail.com",
            Password = "123456"
        });

        if (!loginResponse.IsSuccessStatusCode)
        {
            await _client.PostAsJsonAsync("/api/auth/register", new RegisterDto
            {
                Name = "Admin",
                Email = "luis@mail.com",
                Password = "123456"
            });

            loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new LoginDto
            {
                Email = "luis@mail.com",
                Password = "123456"
            });
        }

        var authResult = await loginResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        return authResult!.Token;
    }

    [Fact]
    public async Task CreateMessage_WithValidToken_ShouldReturnCreated()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var dto = new CreateMessageDto
        {
            To = "1234567890",
            Body = "Test message from integration test"
        };

        var response = await _client.PostAsJsonAsync("/api/messages", dto);

        response.EnsureSuccessStatusCode();
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task CreateMessage_WithoutToken_ShouldReturnUnauthorized()
    {
        var dto = new CreateMessageDto
        {
            To = "1234567890",
            Body = "Test message"
        };

        var response = await _client.PostAsJsonAsync("/api/messages", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}

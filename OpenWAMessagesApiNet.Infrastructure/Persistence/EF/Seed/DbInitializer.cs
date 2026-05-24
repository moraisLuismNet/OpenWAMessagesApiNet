using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.EF.Seed;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("DbInitializer");

        try
        {
            var adminUser = await unitOfWork.Users.GetByEmailAsync("luis@mail.com");
            if (adminUser == null)
            {
                var admin = new User
                {
                    Email = "luis@mail.com",
                    Name = "Admin",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
                    Role = UserRole.Admin,
                    IsActive = true
                };

                await unitOfWork.Users.AddAsync(admin);
                await unitOfWork.CompleteAsync();
                logger.LogInformation("Admin user seeded successfully");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error seeding database");
        }
    }
}

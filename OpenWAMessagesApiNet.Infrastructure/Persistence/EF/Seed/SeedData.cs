using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.EF.Seed;

public static class SeedData
{
    public static void Seed(ModelBuilder modelBuilder)
    {
        var adminId = Guid.NewGuid().ToString();

        modelBuilder.Entity<User>().HasData(new User
        {
            Email = "luis@mail.com",
            Name = "Admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
            Role = UserRole.Admin,
            IsActive = true
        });
    }
}

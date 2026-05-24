using MongoDB.Driver;
using Microsoft.Extensions.Configuration;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.MongoDB;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("MongoDB")
            ?? "mongodb://localhost:27017";
        var databaseName = configuration.GetSection("MongoDbSettings")["DatabaseName"]
            ?? "OpenWAMessagesDb";

        var client = new MongoClient(connectionString);
        _database = client.GetDatabase(databaseName);

        EnsureIndexes();
    }

    public IMongoCollection<User> Users => _database.GetCollection<User>("Users");
    public IMongoCollection<Message> Messages => _database.GetCollection<Message>("Messages");
    public IMongoCollection<AuditLog> AuditLogs => _database.GetCollection<AuditLog>("AuditLogs");

    private void EnsureIndexes()
    {
        var userIndexes = new CreateIndexModel<User>[]
        {
            new (Builders<User>.IndexKeys.Ascending(u => u.Email), new CreateIndexOptions { Unique = true }),
            new (Builders<User>.IndexKeys.Ascending(u => u.PhoneNumber))
        };

        var messageIndexes = new CreateIndexModel<Message>[]
        {
            new (Builders<Message>.IndexKeys.Ascending(m => m.UserId)),
            new (Builders<Message>.IndexKeys.Ascending(m => m.Status))
        };

        var auditLogIndexes = new CreateIndexModel<AuditLog>[]
        {
            new (Builders<AuditLog>.IndexKeys.Ascending(a => a.EntityName)),
            new (Builders<AuditLog>.IndexKeys.Ascending(a => a.EntityId)),
            new (Builders<AuditLog>.IndexKeys.Ascending(a => a.ChangedAt))
        };

        Users.Indexes.CreateMany(userIndexes);
        Messages.Indexes.CreateMany(messageIndexes);
        AuditLogs.Indexes.CreateMany(auditLogIndexes);
    }
}

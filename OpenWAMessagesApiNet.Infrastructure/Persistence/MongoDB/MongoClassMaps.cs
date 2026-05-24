using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.MongoDB;

public static class MongoClassMaps
{
    private static bool _registered;

    public static void Register()
    {
        if (_registered) return;
        _registered = true;

        BsonSerializer.RegisterSerializer(typeof(Guid), new GuidSerializer(BsonType.String));
        BsonSerializer.RegisterSerializer(typeof(DateTime), new DateTimeSerializer(DateTimeKind.Utc, BsonType.DateTime));

        if (!BsonClassMap.IsClassMapRegistered(typeof(User)))
        {
            BsonClassMap.RegisterClassMap<User>(cm =>
            {
                cm.AutoMap();
                cm.MapIdProperty(u => u.Email);
                cm.MapMember(u => u.Role).SetSerializer(new EnumSerializer<UserRole>(BsonType.String));
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(Message)))
        {
            BsonClassMap.RegisterClassMap<Message>(cm =>
            {
                cm.AutoMap();
                cm.MapIdProperty(m => m.Id);
                cm.MapMember(m => m.Status).SetSerializer(new EnumSerializer<MessageStatus>(BsonType.String));
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(AuditLog)))
        {
            BsonClassMap.RegisterClassMap<AuditLog>(cm =>
            {
                cm.AutoMap();
                cm.MapIdProperty(a => a.Id);
                cm.MapMember(a => a.Action).SetSerializer(new EnumSerializer<AuditAction>(BsonType.String));
            });
        }
    }
}

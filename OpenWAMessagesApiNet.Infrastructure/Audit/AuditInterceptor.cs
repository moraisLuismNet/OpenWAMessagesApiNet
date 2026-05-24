using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OpenWAMessagesApiNet.Domain.Common;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;

namespace OpenWAMessagesApiNet.Infrastructure.Audit;

public class AuditInterceptor : ISaveChangesInterceptor
{
    public ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var context = eventData.Context;
        if (context is null)
            return new ValueTask<InterceptionResult<int>>(result);

        var auditLogs = new List<AuditLog>();
        var entries = context.ChangeTracker.Entries<IAuditableEntity>().ToList();

        foreach (var entry in entries)
        {
            var auditLog = new AuditLog
            {
                EntityName = entry.Entity.GetType().Name,
                EntityId = entry.Property("Id").CurrentValue?.ToString() ?? "unknown",
                ChangedBy = entry.Entity.UpdatedBy ?? entry.Entity.CreatedBy,
                ChangedAt = DateTime.UtcNow
            };

            switch (entry.State)
            {
                case EntityState.Added:
                    auditLog.Action = AuditAction.Create;
                    auditLog.NewValues = JsonSerializer.Serialize(GetCurrentValues(entry));
                    break;

                case EntityState.Modified:
                    auditLog.Action = AuditAction.Update;
                    auditLog.OldValues = JsonSerializer.Serialize(GetOriginalValues(entry));
                    auditLog.NewValues = JsonSerializer.Serialize(GetCurrentValues(entry));
                    break;

                case EntityState.Deleted:
                    auditLog.Action = AuditAction.Delete;
                    auditLog.OldValues = JsonSerializer.Serialize(GetOriginalValues(entry));
                    break;
            }

            auditLogs.Add(auditLog);
        }

        if (auditLogs.Count > 0)
        {
            context.Set<AuditLog>().AddRange(auditLogs);
        }

        return new ValueTask<InterceptionResult<int>>(result);
    }

    private static Dictionary<string, object?> GetOriginalValues(EntityEntry entry)
    {
        return entry.Properties
            .Where(p => !p.Metadata.Name.Contains("UpdatedAt"))
            .ToDictionary(p => p.Metadata.Name, p => p.OriginalValue);
    }

    private static Dictionary<string, object?> GetCurrentValues(EntityEntry entry)
    {
        return entry.Properties
            .Where(p => !p.Metadata.Name.Contains("UpdatedAt"))
            .ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);
    }

    public InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        return result;
    }

    public void SavingChangesCanceled(DbContextEventData eventData) { }

    public Task SavingChangesCanceledAsync(DbContextEventData eventData, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        => result;

    public ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        => new ValueTask<int>(result);

    public void SaveChangesFailed(DbContextErrorEventData eventData) { }

    public Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

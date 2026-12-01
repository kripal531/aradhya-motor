using AradhyaMotor.Api.Data;
using AradhyaMotor.Api.Domain;

namespace AradhyaMotor.Api.Services;

public interface IActivityLogger
{
    /// <summary>Adds an activity row to the current unit of work (saved with the caller's SaveChanges).</summary>
    void Log(int? adminId, string action, string entityType, int? entityId, string? details = null);
}

public class ActivityLogger(AppDbContext db) : IActivityLogger
{
    public void Log(int? adminId, string action, string entityType, int? entityId, string? details = null)
    {
        if (details is { Length: > 1000 }) details = details[..1000];
        db.ActivityLogs.Add(new ActivityLog
        {
            AdminUserId = adminId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details,
            CreatedAt = DateTime.UtcNow
        });
    }
}

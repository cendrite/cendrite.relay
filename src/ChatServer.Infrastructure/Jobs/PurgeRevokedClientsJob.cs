using ChatServer.Infrastructure.Persistence.Context;
using ChatServer.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Quartz;

namespace ChatServer.Infrastructure.Jobs;

[DisallowConcurrentExecution]
internal sealed class PurgeRevokedClientsJob(
    ChatServerDbContext context,
    IBlobStore blobStore,
    ILogger<PurgeRevokedClientsJob> logger)
    : IJob
{
    private static readonly TimeSpan RetentionPeriod = TimeSpan.FromDays(30);
    private const int BatchSize = 100;

    public async Task Execute(IJobExecutionContext jobContext)
    {
        var ct = jobContext.CancellationToken;

        try
        {
            var cutoff = DateTime.UtcNow - RetentionPeriod;
            var purged = 0;
            var deleted = BatchSize;

            while (deleted == BatchSize)
            {
                deleted = await PurgeStale(cutoff, ct);
                purged += deleted;
            }

            logger.LogInformation("Purged {Count} clients revoked before {Cutoff:o}.", purged, cutoff);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error purging revoked clients");
        }
    }

    private async Task<int> PurgeStale(DateTime cutoff, CancellationToken ct)
    {
        var clients = await context.Client
            .Where(c => c.Deleted != null && c.Deleted <= cutoff)
            .OrderBy(c => c.Deleted)
            .Include(c => c.Media)
            .Take(BatchSize)
            .ToListAsync(ct);

        foreach (var client in clients)
        {
            foreach (var media in client.Media)
                blobStore.Delete(media.MediaId);

            context.Client.Remove(client);
        }

        await context.SaveChangesAsync(ct);
        context.ChangeTracker.Clear();

        return clients.Count;
    }
}

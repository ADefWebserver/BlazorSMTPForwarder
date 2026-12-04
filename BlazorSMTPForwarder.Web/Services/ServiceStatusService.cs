using Azure.Data.Tables;

namespace BlazorSMTPForwarder.Web.Services;

public enum SmtpServiceState
{
    /// <summary>No heartbeat has ever been recorded (older SMTP service, or never started).</summary>
    Unknown,
    Running,
    /// <summary>A heartbeat exists but is too old: the service stopped or cannot reach storage.</summary>
    NotResponding
}

public sealed record SmtpServiceStatus(SmtpServiceState State, DateTimeOffset? LastHeartbeat, DateTimeOffset? StartedAt);

/// <summary>
/// Reads the heartbeat the SMTP service writes to the SMTPSettings table (SmtpServer / Status) every 30 seconds.
/// </summary>
public class ServiceStatusService
{
    // Three missed heartbeats before the service is reported as not responding.
    private static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(90);

    private readonly TableClient _table;

    public ServiceStatusService(TableServiceClient tableServiceClient)
    {
        _table = tableServiceClient.GetTableClient("SMTPSettings");
    }

    public async Task<SmtpServiceStatus> GetStatusAsync(CancellationToken ct = default)
    {
        try
        {
            var response = await _table.GetEntityIfExistsAsync<TableEntity>("SmtpServer", "Status", cancellationToken: ct);
            if (!response.HasValue || response.Value is null)
                return new SmtpServiceStatus(SmtpServiceState.Unknown, null, null);

            var heartbeat = response.Value.GetDateTimeOffset("LastHeartbeat");
            var started = response.Value.GetDateTimeOffset("StartedAt");
            if (heartbeat is null)
                return new SmtpServiceStatus(SmtpServiceState.Unknown, null, started);

            var state = DateTimeOffset.UtcNow - heartbeat.Value <= StaleAfter
                ? SmtpServiceState.Running
                : SmtpServiceState.NotResponding;
            return new SmtpServiceStatus(state, heartbeat, started);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new SmtpServiceStatus(SmtpServiceState.Unknown, null, null);
        }
    }
}

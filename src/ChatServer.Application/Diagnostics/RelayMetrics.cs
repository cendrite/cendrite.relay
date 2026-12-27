using System.Diagnostics.Metrics;

namespace ChatServer.Application.Diagnostics;

/// <summary>
/// Message throughput, exported through OpenTelemetry. Recording is an in-memory
/// increment; export runs on the exporter's own timer, off the send path.
/// </summary>
public static class RelayMetrics
{
    public const string MeterName = "Cendrite.Relay";
    public const string MessagesInstrumentName = "cendrite.relay.messages";

    private static readonly Meter Meter = new(MeterName);

    private static readonly Counter<long> Messages = Meter.CreateCounter<long>(
        MessagesInstrumentName,
        unit: "{message}",
        description: "Messages taken in by the relay, by what happened to them");

    private static readonly KeyValuePair<string, object?> Delivered = new("outcome", "delivered");
    private static readonly KeyValuePair<string, object?> Stored = new("outcome", "stored");
    private static readonly KeyValuePair<string, object?> Dropped = new("outcome", "dropped");

    /// <summary>Handed to the recipient's live connection.</summary>
    public static void RecordDelivered() => Messages.Add(1, Delivered);

    /// <summary>Persisted for a recipient that is offline.</summary>
    public static void RecordStored(long count)
    {
        if (count > 0)
            Messages.Add(count, Stored);
    }

    /// <summary>Discarded because the recipient is unknown or deleted.</summary>
    public static void RecordDropped() => Messages.Add(1, Dropped);
}

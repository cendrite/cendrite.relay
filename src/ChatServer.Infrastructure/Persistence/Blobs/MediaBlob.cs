namespace ChatServer.Infrastructure.Persistence.Blobs;

internal sealed class MediaBlob
{
    public string MediaId { get; init; } = string.Empty;
    public byte[] Content { get; init; } = [];
}

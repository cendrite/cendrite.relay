namespace ChatServer.Infrastructure.Storage;

internal interface IBlobStore
{
    Task PutAsync(string id, Stream content, CancellationToken ct = default);
    Task<Stream> OpenAsync(string id, CancellationToken ct = default);
}

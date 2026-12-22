using ChatServer.Application.Contracts.Services;
using ChatServer.Infrastructure.Storage;

namespace ChatServer.Infrastructure.Services;

internal sealed class MediaService(IBlobStore blobStore) : IMediaService
{
    public async Task StoreAsync(
        string id,
        Stream content,
        CancellationToken ct = default) => await blobStore.PutAsync(id, content, ct);

    public Task<Stream> GetAsync(string id, CancellationToken ct = default) => blobStore.OpenAsync(id, ct);
}

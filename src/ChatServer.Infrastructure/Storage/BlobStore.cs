using System.Data;
using Npgsql;
using NpgsqlTypes;

namespace ChatServer.Infrastructure.Storage;

internal sealed class BlobStore(NpgsqlDataSource dataSource) : IBlobStore
{
    public async Task PutAsync(string id, Stream content, CancellationToken ct = default)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);

        await using var command = dataSource.CreateCommand(
            "INSERT INTO media_blob (media_id, content) VALUES ($1, $2) " +
            "ON CONFLICT (media_id) DO UPDATE SET content = EXCLUDED.content");
        command.Parameters.Add(new NpgsqlParameter { Value = id });
        command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Bytea, Value = buffer.ToArray() });
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task<Stream> OpenAsync(string id, CancellationToken ct = default)
    {
        var connection = await dataSource.OpenConnectionAsync(ct);
        try
        {
            var command = new NpgsqlCommand("SELECT content FROM media_blob WHERE media_id = $1", connection);
            command.Parameters.Add(new NpgsqlParameter { Value = id });
            var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess | CommandBehavior.SingleRow, ct);

            if (!await reader.ReadAsync(ct))
            {
                await reader.DisposeAsync();
                throw new FileNotFoundException($"No media blob '{id}'.");
            }

            return new BlobReadStream(reader.GetStream(0), reader, connection);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private sealed class BlobReadStream(Stream inner, NpgsqlDataReader reader, NpgsqlConnection connection) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override int Read(Span<byte> buffer) => inner.Read(buffer);
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => inner.ReadAsync(buffer, offset, count, ct);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default) => inner.ReadAsync(buffer, ct);
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask DisposeAsync()
        {
            await inner.DisposeAsync();
            await reader.DisposeAsync();
            await connection.DisposeAsync();
            await base.DisposeAsync();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
                reader.Dispose();
                connection.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

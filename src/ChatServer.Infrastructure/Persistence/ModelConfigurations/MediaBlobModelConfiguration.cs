using ChatServer.Domain.Entities;
using ChatServer.Infrastructure.Persistence.Blobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatServer.Infrastructure.Persistence.ModelConfigurations;

internal sealed class MediaBlobModelConfiguration : IEntityTypeConfiguration<MediaBlob>
{
    public void Configure(EntityTypeBuilder<MediaBlob> builder)
    {
        builder.ToTable("media_blob");

        builder.HasKey(x => x.MediaId)
            .HasName("pk_media_blob");

        builder.Property(x => x.MediaId)
            .HasColumnName("media_id")
            .IsRequired();

        builder.Property(x => x.Content)
            .HasColumnName("content")
            .HasColumnType("bytea")
            .IsRequired();

        builder.HasOne<Media>()
            .WithOne()
            .HasForeignKey<MediaBlob>(x => x.MediaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

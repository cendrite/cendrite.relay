using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChatServer.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222165953_add_media_blob : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "media_blob",
            columns: table => new
            {
                media_id = table.Column<string>(type: "text", nullable: false),
                content = table.Column<byte[]>(type: "bytea", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_media_blob", x => x.media_id);
                table.ForeignKey(
                    name: "FK_media_blob_media_media_id",
                    column: x => x.media_id,
                    principalTable: "media",
                    principalColumn: "media_id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "media_blob");
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedNote.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationTargets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE notifications ADD COLUMN IF NOT EXISTS \"CommentId\" uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE notifications ADD COLUMN IF NOT EXISTS \"NoteId\" uuid NULL;");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE notifications DROP COLUMN IF EXISTS \"CommentId\";");
            migrationBuilder.Sql("ALTER TABLE notifications DROP COLUMN IF EXISTS \"NoteId\";");
        }
    }
}

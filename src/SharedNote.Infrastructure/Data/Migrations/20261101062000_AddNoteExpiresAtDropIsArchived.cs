using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedNote.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNoteExpiresAtDropIsArchived : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop IsArchived index first, then the column
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_notes_IsArchived\";");
            migrationBuilder.Sql("ALTER TABLE notes DROP COLUMN IF EXISTS \"IsArchived\";");

            // Add ExpiresAt column (may already exist if added manually)
            migrationBuilder.Sql(
                "ALTER TABLE notes ADD COLUMN IF NOT EXISTS \"ExpiresAt\" timestamp with time zone NULL;");

            // Add index on ExpiresAt
            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS \"IX_notes_ExpiresAt\" ON notes (\"ExpiresAt\");");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_notes_ExpiresAt\";");
            migrationBuilder.Sql("ALTER TABLE notes DROP COLUMN IF EXISTS \"ExpiresAt\";");

            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "notes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_notes_IsArchived",
                table: "notes",
                column: "IsArchived");
        }
    }
}


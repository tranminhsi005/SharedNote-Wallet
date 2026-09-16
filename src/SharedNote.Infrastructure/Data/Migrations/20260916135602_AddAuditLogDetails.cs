using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedNote.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditLogDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NewValue",
                table: "audit_logs");

            migrationBuilder.RenameColumn(
                name: "OldValue",
                table: "audit_logs",
                newName: "Details");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "audit_logs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "NoteId",
                table: "audit_logs",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NoteId",
                table: "audit_logs");

            migrationBuilder.RenameColumn(
                name: "Details",
                table: "audit_logs",
                newName: "OldValue");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "audit_logs",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "NewValue",
                table: "audit_logs",
                type: "text",
                nullable: true);
        }
    }
}

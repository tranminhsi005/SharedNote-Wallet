using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedNote.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWalletAuditLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "wallet_audit_logs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WalletId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntityType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: true),
                    OldValue = table.Column<string>(type: "jsonb", nullable: true),
                    NewValue = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wallet_audit_logs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wallet_audit_logs_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_wallet_audit_logs_wallets_WalletId",
                        column: x => x.WalletId,
                        principalTable: "wallets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_wallet_audit_logs_Action",
                table: "wallet_audit_logs",
                column: "Action");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_audit_logs_CreatedAt",
                table: "wallet_audit_logs",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_audit_logs_EntityType_EntityId",
                table: "wallet_audit_logs",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_wallet_audit_logs_UserId",
                table: "wallet_audit_logs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_audit_logs_WalletId",
                table: "wallet_audit_logs",
                column: "WalletId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wallet_audit_logs");
        }
    }
}

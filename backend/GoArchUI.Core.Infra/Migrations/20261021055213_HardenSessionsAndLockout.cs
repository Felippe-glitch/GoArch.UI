using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GoArchUI.Core.Infra.Migrations
{
    /// <inheritdoc />
    public partial class HardenSessionsAndLockout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "last_failed_login_at",
                schema: "public",
                table: "users",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "trusted_devices_valid_after",
                schema: "public",
                table: "users",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "absolute_expires_at",
                schema: "public",
                table: "user_sessions",
                type: "timestamp without time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "family_id",
                schema: "public",
                table: "user_sessions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "revocation_reason",
                schema: "public",
                table: "user_sessions",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            // Existing sessions: each one starts its own family. The login behind a legacy chain is
            // unknown, so it gets the default 30-day ceiling from its latest rotation, never less than
            // its current expiration. Past revocations recorded no reason: marked UNKNOWN, none of them
            // counts as a rotation, which would turn a stale cookie into "revoke every session".
            migrationBuilder.Sql("""
                UPDATE public.user_sessions
                SET family_id = id,
                    absolute_expires_at = GREATEST(expires_at, created_at + interval '30 days'),
                    revocation_reason = CASE WHEN revoked_at IS NOT NULL THEN 'UNKNOWN' END;
                """);

            // Keys written before encryption at rest stay readable in plain text, and the newest one
            // would keep protecting new payloads for up to 90 days. They only protect short-lived data
            // (OAuth state, the 5-minute External cookie), so dropping them costs at most an external
            // login in flight during the deploy; the next request writes a fresh, encrypted key.
            migrationBuilder.Sql("DELETE FROM public.data_protection_keys;");

            migrationBuilder.CreateTable(
                name: "trusted_devices",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    expires_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    last_used_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    failed_login_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    last_failed_login_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    lockout_end = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trusted_devices", x => x.id);
                    table.ForeignKey(
                        name: "FK_trusted_devices_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "public",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_user_sessions_expires_at",
                schema: "public",
                table: "user_sessions",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "IX_trusted_devices_expires_at",
                schema: "public",
                table: "trusted_devices",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "IX_trusted_devices_token_hash",
                schema: "public",
                table: "trusted_devices",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_trusted_devices_user_id",
                schema: "public",
                table: "trusted_devices",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "trusted_devices",
                schema: "public");

            migrationBuilder.DropIndex(
                name: "IX_user_sessions_expires_at",
                schema: "public",
                table: "user_sessions");

            migrationBuilder.DropColumn(
                name: "last_failed_login_at",
                schema: "public",
                table: "users");

            migrationBuilder.DropColumn(
                name: "trusted_devices_valid_after",
                schema: "public",
                table: "users");

            migrationBuilder.DropColumn(
                name: "absolute_expires_at",
                schema: "public",
                table: "user_sessions");

            migrationBuilder.DropColumn(
                name: "family_id",
                schema: "public",
                table: "user_sessions");

            migrationBuilder.DropColumn(
                name: "revocation_reason",
                schema: "public",
                table: "user_sessions");
        }
    }
}

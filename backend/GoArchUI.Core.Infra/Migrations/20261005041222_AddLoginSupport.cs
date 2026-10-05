using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GoArchUI.Core.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddLoginSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "failed_login_count",
                schema: "public",
                table: "users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "lockout_end",
                schema: "public",
                table: "users",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_sessions_refresh_token_hash",
                schema: "public",
                table: "user_sessions",
                column: "refresh_token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_user_sessions_refresh_token_hash",
                schema: "public",
                table: "user_sessions");

            migrationBuilder.DropColumn(
                name: "failed_login_count",
                schema: "public",
                table: "users");

            migrationBuilder.DropColumn(
                name: "lockout_end",
                schema: "public",
                table: "users");
        }
    }
}

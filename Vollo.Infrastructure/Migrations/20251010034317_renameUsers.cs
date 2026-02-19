using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vollo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class renameUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "01978f6e-267c-7c96-b179-d2e08d73f69b",
                columns: new[] { "Email", "FullName", "NormalizedEmail", "NormalizedUserName", "UserName" },
                values: new object[] { "admin@vollo.com", "vollo admin", "ADMIN@VOLLO.COM", "ADMIN@VOLLO.COM", "admin@vollo.com" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "8f6b2a34-0b19-4b27-91d0-ec4f74f1a29c",
                columns: new[] { "Email", "FullName", "NormalizedEmail", "NormalizedUserName", "UserName" },
                values: new object[] { "user@vollo.com", "vollo user", "USER@VOLLO.COM", "USER@VOLLO.COM", "user@vollo.com" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "01978f6e-267c-7c96-b179-d2e08d73f69b",
                columns: new[] { "Email", "FullName", "NormalizedEmail", "NormalizedUserName", "UserName" },
                values: new object[] { "admin@tickify.com", "tickify admin", "ADMIN@TICKIFY.COM", "ADMIN@TICKIFY.COM", "admin@tickify.com" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "8f6b2a34-0b19-4b27-91d0-ec4f74f1a29c",
                columns: new[] { "Email", "FullName", "NormalizedEmail", "NormalizedUserName", "UserName" },
                values: new object[] { "user@tickify.com", "tickify user", "USER@TICKIFY.COM", "USER@TICKIFY.COM", "user@tickify.com" });
        }
    }
}

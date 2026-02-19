using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vollo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class seedPhones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "01978f6e-267c-7c96-b179-d2e08d73f69b",
                column: "PhoneNumber",
                value: "01030632293");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "8f6b2a34-0b19-4b27-91d0-ec4f74f1a29c",
                column: "PhoneNumber",
                value: "01030632200");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "01978f6e-267c-7c96-b179-d2e08d73f69b",
                column: "PhoneNumber",
                value: null);

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "8f6b2a34-0b19-4b27-91d0-ec4f74f1a29c",
                column: "PhoneNumber",
                value: null);
        }
    }
}

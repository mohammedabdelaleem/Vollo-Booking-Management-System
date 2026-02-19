using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vollo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Updatation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "01978f6e-267c-7c96-b179-d2e08d73f69b",
                column: "PhoneNumber",
                value: "01030608090");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "01978f6e-267c-7c96-b179-d2e08d73f69b",
                column: "PhoneNumber",
                value: "01030632293");
        }
    }
}

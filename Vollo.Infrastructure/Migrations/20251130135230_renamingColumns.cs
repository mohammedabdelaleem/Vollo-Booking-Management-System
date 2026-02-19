using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vollo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class renamingColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UpdattedBy",
                table: "Villas",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdattedBy",
                table: "VillaNumbers",
                newName: "UpdatedBy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Villas",
                newName: "UpdattedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "VillaNumbers",
                newName: "UpdattedBy");
        }
    }
}

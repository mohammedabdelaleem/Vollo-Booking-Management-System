using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Vollo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class seedVillas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Villas",
                columns: new[] { "Id", "Capacity", "CreatedDate", "Description", "ImageUrl", "Location", "Name", "PricePerNight", "UpdatedDate" },
                values: new object[,]
                {
                    { 1, 8, new DateTime(2025, 10, 9, 0, 0, 0, 0, DateTimeKind.Unspecified), "A stunning beachfront villa with private pool and ocean views.", "1.jpg", "Malibu, California", "Luxury Beachfront Villa", 1200.00m, null },
                    { 2, 6, new DateTime(2025, 10, 9, 0, 0, 0, 0, DateTimeKind.Unspecified), "Cozy retreat with breathtaking mountain views and outdoor hot tub.", "2.jpg", "Aspen, Colorado", "Mountain View Retreat", 750.00m, null },
                    { 3, 10, new DateTime(2025, 10, 9, 0, 0, 0, 0, DateTimeKind.Unspecified), "Modern villa located in the heart of the desert, with private garden and pool.", "3.jpg", "Dubai, UAE", "Desert Oasis Villa", 950.00m, null },
                    { 4, 5, new DateTime(2025, 10, 9, 0, 0, 0, 0, DateTimeKind.Unspecified), "A tropical-style villa surrounded by lush greenery and palm trees.", "4.avif", "Bali, Indonesia", "Tropical Paradise Villa", 600.00m, null },
                    { 5, 4, new DateTime(2025, 10, 9, 0, 0, 0, 0, DateTimeKind.Unspecified), "Elegant villa overlooking the city skyline, perfect for business or leisure stays.", "5.jpg", "New York, USA", "City Lights Villa", 850.00m, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Villas",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Villas",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Villas",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Villas",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Villas",
                keyColumn: "Id",
                keyValue: 5);
        }
    }
}

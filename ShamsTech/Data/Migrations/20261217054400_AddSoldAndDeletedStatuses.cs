using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ShamsTech.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSoldAndDeletedStatuses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "ListingStatuses",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 4, "Sold" },
                    { 5, "Deleted" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ListingStatuses",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "ListingStatuses",
                keyColumn: "Id",
                keyValue: 5);
        }
    }
}

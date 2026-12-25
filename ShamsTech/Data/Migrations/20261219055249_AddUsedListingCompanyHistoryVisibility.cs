using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShamsTech.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUsedListingCompanyHistoryVisibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsHiddenFromCompanyHistory",
                table: "UsedListings",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsHiddenFromCompanyHistory",
                table: "UsedListings");
        }
    }
}

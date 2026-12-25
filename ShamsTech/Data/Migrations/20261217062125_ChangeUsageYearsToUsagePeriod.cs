
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShamsTech.Data.Migrations
{
    public partial class ChangeUsageYearsToUsagePeriod : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Remove the old constraint
            migrationBuilder.DropCheckConstraint(
                name: "CK_UsedListings_Price",
                table: "UsedListings");

            // 2. Remove the old column
            migrationBuilder.DropColumn(
                name: "UsageYears",
                table: "UsedListings");

            // 3. Add the new string column
            migrationBuilder.AddColumn<string>(
                name: "UsagePeriod",
                table: "UsedListings",
                type: "nvarchar(max)",
                nullable: true);

            // 4. Recreate the constraint without UsageYears
            migrationBuilder.AddCheckConstraint(
                name: "CK_UsedListings_Price",
                table: "UsedListings",
                sql: "[Price] >= 0 AND [CommissionAmount] >= 0");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_UsedListings_Price",
                table: "UsedListings");

            migrationBuilder.DropColumn(
                name: "UsagePeriod",
                table: "UsedListings");

            migrationBuilder.AddColumn<int>(
                name: "UsageYears",
                table: "UsedListings",
                type: "int",
                nullable: true);

            // Restore the original constraint
            migrationBuilder.AddCheckConstraint(
                name: "CK_UsedListings_Price",
                table: "UsedListings",
                sql: "[Price] >= 0 AND [CommissionAmount] >= 0 AND ([UsageYears] IS NULL OR [UsageYears] >= 0)");
        }
    }
}

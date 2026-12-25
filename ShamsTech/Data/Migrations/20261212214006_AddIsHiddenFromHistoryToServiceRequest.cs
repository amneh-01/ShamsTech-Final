using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShamsTech.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddIsHiddenFromHistoryToServiceRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsHiddenFromHistory",
                table: "ServiceRequests",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsHiddenFromHistory",
                table: "ServiceRequests");
        }
    }
}

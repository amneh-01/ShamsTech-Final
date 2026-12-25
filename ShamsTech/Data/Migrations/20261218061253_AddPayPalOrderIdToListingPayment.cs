using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShamsTech.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPayPalOrderIdToListingPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PayPalOrderId",
                table: "ListingPayments",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PayPalOrderId",
                table: "ListingPayments");
        }
    }
}

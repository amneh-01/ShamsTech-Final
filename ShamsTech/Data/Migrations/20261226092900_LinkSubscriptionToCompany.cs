using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShamsTech.Data.Migrations
{
    /// <inheritdoc />
    public partial class LinkSubscriptionToCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CompanySubscriptions_EnergyCompanyProfiles_CompanyId",
                table: "CompanySubscriptions");

            migrationBuilder.AddForeignKey(
                name: "FK_CompanySubscriptions_Companies_CompanyId",
                table: "CompanySubscriptions",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CompanySubscriptions_Companies_CompanyId",
                table: "CompanySubscriptions");

            migrationBuilder.AddForeignKey(
                name: "FK_CompanySubscriptions_EnergyCompanyProfiles_CompanyId",
                table: "CompanySubscriptions",
                column: "CompanyId",
                principalTable: "EnergyCompanyProfiles",
                principalColumn: "CompanyId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShamsTech.Data.Migrations
{
    public partial class AddDatabaseTrackingAndCompanyEvaluations : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TrackingSteps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestTypeId = table.Column<int>(type: "int", nullable: false),
                    StepOrder = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    StepName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrackingSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TrackingSteps_RequestTypes_RequestTypeId",
                        column: x => x.RequestTypeId,
                        principalTable: "RequestTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "TrackingSteps",
                columns: new[] { "Id", "RequestTypeId", "StepOrder", "Version", "StepName", "IsActive" },
                values: new object[,]
                {
                    { 1, 1, 1, 1, "Site Inspection", true },
                    { 2, 1, 2, 1, "System Design", true },
                    { 3, 1, 3, 1, "Equipment Installation", true },
                    { 4, 1, 4, 1, "Testing and Handover", true },
                    { 5, 2, 1, 1, "System Inspection", true },
                    { 6, 2, 2, 1, "Fault Diagnosis", true },
                    { 7, 2, 3, 1, "Repair and Maintenance", true },
                    { 8, 2, 4, 1, "Final Testing", true },
                    { 9, 3, 1, 1, "Site Preparation", true },
                    { 10, 3, 2, 1, "Solar Panel Cleaning", true },
                    { 11, 3, 3, 1, "System Inspection", true },
                    { 12, 3, 4, 1, "Service Completion", true },
                    { 13, 4, 1, 1, "Service Preparation", true },
                    { 14, 4, 2, 1, "Service Execution", true },
                    { 15, 4, 3, 1, "Final Review", true },
                    { 16, 1, 1, 2, "Site Inspection", true },
                    { 17, 1, 2, 2, "System Design", true },
                    { 18, 1, 3, 2, "Equipment Preparation", true },
                    { 19, 1, 4, 2, "Installation", true },
                    { 20, 1, 5, 2, "Testing", true },
                    { 21, 1, 6, 2, "Complete", true },
                    { 22, 2, 1, 2, "Initial Diagnosis", true },
                    { 23, 2, 2, 2, "Repair and Maintenance", true },
                    { 24, 2, 3, 2, "Testing", true },
                    { 25, 2, 4, 2, "Complete", true },
                    { 26, 3, 1, 2, "Schedule", true },
                    { 27, 3, 2, 2, "Cleaning", true },
                    { 28, 3, 3, 2, "Complete", true },
                    { 29, 4, 1, 2, "Service Preparation", true },
                    { 30, 4, 2, 2, "Execution", true },
                    { 31, 4, 3, 2, "Final Review", true }
                });

            migrationBuilder.AddColumn<int>(
                name: "TrackingStepId",
                table: "ServiceTrackings",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TrackingSteps_RequestTypeId_Version_StepOrder",
                table: "TrackingSteps",
                columns: new[] { "RequestTypeId", "Version", "StepOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceTrackings_TrackingStepId",
                table: "ServiceTrackings",
                column: "TrackingStepId");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceTrackings_TrackingSteps_TrackingStepId",
                table: "ServiceTrackings",
                column: "TrackingStepId",
                principalTable: "TrackingSteps",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Link existing tracking rows by their current request type and order.
            // Rows that no longer have a matching configured stage remain intact with a null link.
            migrationBuilder.Sql(@"
UPDATE st
SET st.TrackingStepId = ts.Id
FROM ServiceTrackings st
INNER JOIN ServiceOffers so ON so.Id = st.OfferId
INNER JOIN ServiceRequests sr ON sr.Id = so.RequestId
INNER JOIN TrackingSteps ts
    ON ts.RequestTypeId = sr.RequestTypeId
   AND ts.StepOrder = st.StepOrder
   AND ts.Version = 1;
");

            migrationBuilder.CreateTable(
                name: "ServiceTrackingHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServiceTrackingId = table.Column<int>(type: "int", nullable: false),
                    OldStatusId = table.Column<int>(type: "int", nullable: true),
                    NewStatusId = table.Column<int>(type: "int", nullable: false),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceTrackingHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceTrackingHistory_AspNetUsers_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ServiceTrackingHistory_ServiceTrackings_ServiceTrackingId",
                        column: x => x.ServiceTrackingId,
                        principalTable: "ServiceTrackings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceTrackingHistory_TrackingStatuses_NewStatusId",
                        column: x => x.NewStatusId,
                        principalTable: "TrackingStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
    name: "IX_ServiceTrackingHistory_ServiceTrackingId",
    table: "ServiceTrackingHistory",
    column: "ServiceTrackingId");
            migrationBuilder.CreateIndex(
                name: "IX_ServiceTrackingHistory_NewStatusId",
                table: "ServiceTrackingHistory",
                column: "NewStatusId");
            migrationBuilder.CreateIndex(
                name: "IX_ServiceTrackingHistory_UpdatedByUserId",
                table: "ServiceTrackingHistory",
                column: "UpdatedByUserId");

            // Preserve the current state of pre-existing tracking records as their first history entry.
            migrationBuilder.Sql(@"
INSERT INTO ServiceTrackingHistory (ServiceTrackingId, OldStatusId, NewStatusId, UpdatedByUserId, UpdatedAt)
SELECT Id, NULL, StatusId, NULL, UpdatedAt
FROM ServiceTrackings;
");

            migrationBuilder.CreateTable(
                name: "CompanyEvaluations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyEvaluations", x => x.Id);
                    table.CheckConstraint("CK_CompanyEvaluations_Rating", "Rating >= 1 AND Rating <= 5");
                    table.ForeignKey(
                        name: "FK_CompanyEvaluations_CustomerProfiles_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "CustomerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompanyEvaluations_EnergyCompanyProfiles_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "EnergyCompanyProfiles",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompanyEvaluations_ServiceRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "ServiceRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex("IX_CompanyEvaluations_CustomerId", "CompanyEvaluations", "CustomerId");
            migrationBuilder.CreateIndex("IX_CompanyEvaluations_CompanyId", "CompanyEvaluations", "CompanyId");
            migrationBuilder.CreateIndex("IX_CompanyEvaluations_RequestId", "CompanyEvaluations", "RequestId", unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "CompanyEvaluations");
            migrationBuilder.DropTable(name: "ServiceTrackingHistory");
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceTrackings_TrackingSteps_TrackingStepId",
                table: "ServiceTrackings");
            migrationBuilder.DropIndex(
                name: "IX_ServiceTrackings_TrackingStepId",
                table: "ServiceTrackings");
            migrationBuilder.DropColumn(name: "TrackingStepId", table: "ServiceTrackings");
            migrationBuilder.DropTable(name: "TrackingSteps");
        }
    }
}

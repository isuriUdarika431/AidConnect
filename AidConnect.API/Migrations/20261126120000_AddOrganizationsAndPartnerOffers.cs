using AidConnect.API.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AidConnect.API.Migrations;

[Migration("20261126120000_AddOrganizationsAndPartnerOffers")]
public partial class AddOrganizationsAndPartnerOffers : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Organizations",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                OrganizationType = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                Country = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                ContactPerson = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Email = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                PhoneNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Organizations", x => x.Id));


        migrationBuilder.CreateTable(
            name: "CitizenProfiles",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<int>(type: "int", nullable: false),
                HouseholdType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                HouseholdSize = table.Column<int>(type: "int", nullable: false),
                Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                PreferredLanguage = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                AccessibilityNeeds = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                EmergencyContactName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                EmergencyContactPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CitizenProfiles", x => x.Id);
                table.ForeignKey("FK_CitizenProfiles_Users_UserId", x => x.UserId, "Users", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AidRequestHistories",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                AidRequestId = table.Column<int>(type: "int", nullable: false),
                ChangedByUserId = table.Column<int>(type: "int", nullable: false),
                ChangedByName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                EventType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PreviousStatus = table.Column<string>(type: "nvarchar(max)", nullable: false),
                NewStatus = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AidRequestHistories", x => x.Id);
                table.ForeignKey("FK_AidRequestHistories_AidRequests_AidRequestId", x => x.AidRequestId, "AidRequests", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AidRequestFeedback",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                AidRequestId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<int>(type: "int", nullable: false),
                Rating = table.Column<int>(type: "int", nullable: false),
                Comments = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AidRequestFeedback", x => x.Id);
                table.ForeignKey("FK_AidRequestFeedback_AidRequests_AidRequestId", x => x.AidRequestId, "AidRequests", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_AidRequestFeedback_Users_UserId", x => x.UserId, "Users", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(name: "IX_CitizenProfiles_UserId", table: "CitizenProfiles", column: "UserId", unique: true);
        migrationBuilder.CreateIndex(name: "IX_AidRequestHistories_AidRequestId_CreatedAt", table: "AidRequestHistories", columns: new[] { "AidRequestId", "CreatedAt" });
        migrationBuilder.CreateIndex(name: "IX_AidRequestFeedback_AidRequestId", table: "AidRequestFeedback", column: "AidRequestId", unique: true);
        migrationBuilder.CreateIndex(name: "IX_AidRequestFeedback_UserId", table: "AidRequestFeedback", column: "UserId");

        migrationBuilder.AddColumn<int>(
            name: "OrganizationId",
            table: "Users",
            type: "int",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "PartnerAssistanceOffers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                OrganizationId = table.Column<int>(type: "int", nullable: false),
                SubmittedByUserId = table.Column<int>(type: "int", nullable: false),
                Category = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Quantity = table.Column<int>(type: "int", nullable: false),
                Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Location = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                ReviewedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ReviewNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PartnerAssistanceOffers", x => x.Id);
                table.ForeignKey("FK_PartnerAssistanceOffers_Organizations_OrganizationId", x => x.OrganizationId, "Organizations", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_PartnerAssistanceOffers_Users_SubmittedByUserId", x => x.SubmittedByUserId, "Users", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(name: "IX_Users_OrganizationId", table: "Users", column: "OrganizationId");
        migrationBuilder.CreateIndex(name: "IX_PartnerAssistanceOffers_OrganizationId", table: "PartnerAssistanceOffers", column: "OrganizationId");
        migrationBuilder.CreateIndex(name: "IX_PartnerAssistanceOffers_SubmittedByUserId", table: "PartnerAssistanceOffers", column: "SubmittedByUserId");
        migrationBuilder.AddForeignKey(
            name: "FK_Users_Organizations_OrganizationId",
            table: "Users",
            column: "OrganizationId",
            principalTable: "Organizations",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_Users_Organizations_OrganizationId", table: "Users");
        migrationBuilder.DropTable(name: "PartnerAssistanceOffers");
        migrationBuilder.DropTable(name: "AidRequestFeedback");
        migrationBuilder.DropTable(name: "AidRequestHistories");
        migrationBuilder.DropTable(name: "CitizenProfiles");
        migrationBuilder.DropIndex(name: "IX_Users_OrganizationId", table: "Users");
        migrationBuilder.DropColumn(name: "OrganizationId", table: "Users");
        migrationBuilder.DropTable(name: "Organizations");
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AidConnect.API.Migrations
{
    /// <inheritdoc />
    public partial class AddHumanOverrideAndAuditFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FinalPriority",
                table: "AIRecommendations",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "HumanOverridePriority",
                table: "AIRecommendations",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RecommendedPriority",
                table: "AIRecommendations",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FinalPriority",
                table: "AIRecommendations");

            migrationBuilder.DropColumn(
                name: "HumanOverridePriority",
                table: "AIRecommendations");

            migrationBuilder.DropColumn(
                name: "RecommendedPriority",
                table: "AIRecommendations");
        }
    }
}

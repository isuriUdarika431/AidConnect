
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AidConnect.API.Migrations
{
    public partial class SetExistingVolunteerVerificationStatus : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE Volunteers SET VerificationStatus = 'Pending' WHERE VerificationStatus = '' OR VerificationStatus IS NULL"
            );
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE Volunteers SET VerificationStatus = '' WHERE VerificationStatus = 'Pending'"
            );
        }
    }
}


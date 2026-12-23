using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NormalizePendingAdminActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "AspNetUsers"
                SET "IsActiveUser" = FALSE
                WHERE "UserType" = 'Admin'
                    AND "ApprovalStatus" IN (1, 3);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "AspNetUsers"
                SET "IsActiveUser" = TRUE
                WHERE "UserType" = 'Admin'
                    AND "ApprovalStatus" IN (1, 3);
                """);
        }
    }
}

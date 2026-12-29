using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPharmacyCreditEligibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CreditEligible",
                table: "AspNetUsers",
                type: "boolean",
                nullable: true,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreditEligible",
                table: "AspNetUsers");
        }
    }
}

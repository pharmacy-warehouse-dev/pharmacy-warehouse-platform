using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminDeactivationReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Admin_DeactivationReason",
                table: "AspNetUsers",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Admin_DeactivationReason",
                table: "AspNetUsers");
        }
    }
}

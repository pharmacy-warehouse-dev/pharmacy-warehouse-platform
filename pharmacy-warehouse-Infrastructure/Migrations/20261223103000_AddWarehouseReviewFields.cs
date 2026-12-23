using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWarehouseReviewFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Warehouse_DeactivationReason",
                table: "AspNetUsers",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Warehouse_RejectionReason",
                table: "AspNetUsers",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Warehouse_ReviewedByAdminId",
                table: "AspNetUsers",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_Warehouse_ReviewedByAdminId",
                table: "AspNetUsers",
                column: "Warehouse_ReviewedByAdminId");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_Warehouse_ReviewedByAdminId",
                table: "AspNetUsers",
                column: "Warehouse_ReviewedByAdminId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_Warehouse_ReviewedByAdminId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_Warehouse_ReviewedByAdminId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Warehouse_DeactivationReason",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Warehouse_RejectionReason",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Warehouse_ReviewedByAdminId",
                table: "AspNetUsers");
        }
    }
}

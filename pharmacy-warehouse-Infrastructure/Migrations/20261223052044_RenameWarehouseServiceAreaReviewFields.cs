using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameWarehouseServiceAreaReviewFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WarehouseServiceAreas_AspNetUsers_ApprovedByAdminId",
                table: "WarehouseServiceAreas");

            migrationBuilder.RenameColumn(
                name: "ApprovedByAdminId",
                table: "WarehouseServiceAreas",
                newName: "ReviewedByAdmin");

            migrationBuilder.RenameColumn(
                name: "ApprovedAt",
                table: "WarehouseServiceAreas",
                newName: "ReviewedAt");

            migrationBuilder.RenameIndex(
                name: "IX_WarehouseServiceAreas_ApprovedByAdminId",
                table: "WarehouseServiceAreas",
                newName: "IX_WarehouseServiceAreas_ReviewedByAdmin");

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "WarehouseServiceAreas",
                type: "text",
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_WarehouseServiceAreas_AspNetUsers_ReviewedByAdmin",
                table: "WarehouseServiceAreas",
                column: "ReviewedByAdmin",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WarehouseServiceAreas_AspNetUsers_ReviewedByAdmin",
                table: "WarehouseServiceAreas");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "WarehouseServiceAreas");

            migrationBuilder.RenameColumn(
                name: "ReviewedByAdmin",
                table: "WarehouseServiceAreas",
                newName: "ApprovedByAdminId");

            migrationBuilder.RenameColumn(
                name: "ReviewedAt",
                table: "WarehouseServiceAreas",
                newName: "ApprovedAt");

            migrationBuilder.RenameIndex(
                name: "IX_WarehouseServiceAreas_ReviewedByAdmin",
                table: "WarehouseServiceAreas",
                newName: "IX_WarehouseServiceAreas_ApprovedByAdminId");

            migrationBuilder.AddForeignKey(
                name: "FK_WarehouseServiceAreas_AspNetUsers_ApprovedByAdminId",
                table: "WarehouseServiceAreas",
                column: "ApprovedByAdminId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixEfModelDrift : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WarehouseItems_AspNetUsers_WarehouseId1",
                table: "WarehouseItems");

            migrationBuilder.DropIndex(
                name: "IX_WarehouseServiceAreas_WarehouseId",
                table: "WarehouseServiceAreas");

            migrationBuilder.DropIndex(
                name: "IX_WarehouseItems_WarehouseId1",
                table: "WarehouseItems");

            migrationBuilder.DropColumn(
                name: "WarehouseId1",
                table: "WarehouseItems");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "Drugs");

            migrationBuilder.AlterColumn<string>(
                name: "RejectionReason",
                table: "WarehouseServiceAreas",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseServiceAreas_WarehouseId_Active",
                table: "WarehouseServiceAreas",
                column: "WarehouseId",
                unique: true,
                filter: "\"IsActive\" = true");
            migrationBuilder.Sql(
                    "UPDATE \"AspNetUsers\" SET \"SearchVisible\" = false, \"CanReceiveOrders\" = false " +
                    "WHERE \"AccountType\" = 3 AND \"ApprovalStatus\" <> 2;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WarehouseServiceAreas_WarehouseId_Active",
                table: "WarehouseServiceAreas");

            migrationBuilder.AlterColumn<string>(
                name: "RejectionReason",
                table: "WarehouseServiceAreas",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WarehouseId1",
                table: "WarehouseItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Quantity",
                table: "Drugs",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseServiceAreas_WarehouseId",
                table: "WarehouseServiceAreas",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseItems_WarehouseId1",
                table: "WarehouseItems",
                column: "WarehouseId1");

            migrationBuilder.AddForeignKey(
                name: "FK_WarehouseItems_AspNetUsers_WarehouseId1",
                table: "WarehouseItems",
                column: "WarehouseId1",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }
    }
}

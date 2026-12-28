using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemovePharmacyBranchAccountFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_ParentPharmacyId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_ParentPharmacyId",
                table: "AspNetUsers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AspNetUsers_PharmacyRequiredFields",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "IsOwner",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ParentPharmacyId",
                table: "AspNetUsers");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AspNetUsers_PharmacyRequiredFields",
                table: "AspNetUsers",
                sql: "\"UserType\" <> 'Pharmacy' OR (\"Name\" IS NOT NULL AND length(trim(\"Name\")) > 0 AND \"OwnerPhone\" IS NOT NULL AND length(trim(\"OwnerPhone\")) > 0 AND \"PurchasingManagerPhone\" IS NOT NULL AND length(trim(\"PurchasingManagerPhone\")) > 0 AND \"WhatsappPhone\" IS NOT NULL AND length(trim(\"WhatsappPhone\")) > 0 AND \"Governorate\" IS NOT NULL AND length(trim(\"Governorate\")) > 0 AND \"DistrictOrMarkaz\" IS NOT NULL AND length(trim(\"DistrictOrMarkaz\")) > 0 AND \"Street\" IS NOT NULL AND length(trim(\"Street\")) > 0 AND \"LicensePhoto\" IS NOT NULL AND length(trim(\"LicensePhoto\")) > 0 AND \"LocationPin\" IS NOT NULL AND ST_SRID(\"LocationPin\") = 4326 AND ST_X(\"LocationPin\") BETWEEN -180 AND 180 AND ST_Y(\"LocationPin\") BETWEEN -90 AND 90)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AspNetUsers_PharmacyRequiredFields",
                table: "AspNetUsers");

            migrationBuilder.AddColumn<bool>(
                name: "IsOwner",
                table: "AspNetUsers",
                type: "boolean",
                nullable: true,
                defaultValue: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentPharmacyId",
                table: "AspNetUsers",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_ParentPharmacyId",
                table: "AspNetUsers",
                column: "ParentPharmacyId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AspNetUsers_PharmacyRequiredFields",
                table: "AspNetUsers",
                sql: "\"UserType\" <> 'Pharmacy' OR (\"Name\" IS NOT NULL AND length(trim(\"Name\")) > 0 AND \"OwnerPhone\" IS NOT NULL AND length(trim(\"OwnerPhone\")) > 0 AND \"PurchasingManagerPhone\" IS NOT NULL AND length(trim(\"PurchasingManagerPhone\")) > 0 AND \"WhatsappPhone\" IS NOT NULL AND length(trim(\"WhatsappPhone\")) > 0 AND \"Governorate\" IS NOT NULL AND length(trim(\"Governorate\")) > 0 AND \"DistrictOrMarkaz\" IS NOT NULL AND length(trim(\"DistrictOrMarkaz\")) > 0 AND \"Street\" IS NOT NULL AND length(trim(\"Street\")) > 0 AND \"LicensePhoto\" IS NOT NULL AND length(trim(\"LicensePhoto\")) > 0 AND \"LocationPin\" IS NOT NULL AND ST_SRID(\"LocationPin\") = 4326 AND ST_X(\"LocationPin\") BETWEEN -180 AND 180 AND ST_Y(\"LocationPin\") BETWEEN -90 AND 90 AND ((\"IsOwner\" = TRUE AND \"ParentPharmacyId\" IS NULL) OR (\"IsOwner\" = FALSE AND \"ParentPharmacyId\" IS NOT NULL)))");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_ParentPharmacyId",
                table: "AspNetUsers",
                column: "ParentPharmacyId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}

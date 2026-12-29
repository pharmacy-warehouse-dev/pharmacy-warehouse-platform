using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPharmacyBranches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PharmacyBranches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentPharmacyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    OwnerPhone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PurchasingManagerPhone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    WhatsappPhone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Governorate = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DistrictOrMarkaz = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Street = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    LocationPin = table.Column<Point>(type: "geometry(Point,4326)", nullable: false),
                    LicensePhoto = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    ApprovalStatus = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ReviewedByAdminId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DeactivationReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PharmacyBranches", x => x.Id);
                    table.CheckConstraint("CK_PharmacyBranches_ApprovalStatus", "\"ApprovalStatus\" IN (1, 2, 3)");
                    table.CheckConstraint("CK_PharmacyBranches_LocationPin", "ST_SRID(\"LocationPin\") = 4326 AND ST_X(\"LocationPin\") BETWEEN -180 AND 180 AND ST_Y(\"LocationPin\") BETWEEN -90 AND 90");
                    table.ForeignKey(
                        name: "FK_PharmacyBranches_AspNetUsers_ParentPharmacyId",
                        column: x => x.ParentPharmacyId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PharmacyBranches_AspNetUsers_ReviewedByAdminId",
                        column: x => x.ReviewedByAdminId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PharmacyBranches_ParentPharmacyId",
                table: "PharmacyBranches",
                column: "ParentPharmacyId");

            migrationBuilder.CreateIndex(
                name: "IX_PharmacyBranches_ReviewedByAdminId",
                table: "PharmacyBranches",
                column: "ReviewedByAdminId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PharmacyBranches");
        }
    }
}

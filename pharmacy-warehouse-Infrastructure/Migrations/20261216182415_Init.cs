using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PublicId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AccountType = table.Column<int>(type: "integer", nullable: false),
                    ApprovalStatus = table.Column<int>(type: "integer", nullable: false),
                    IsActiveUser = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    UserType = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: true),
                    Patient_WhatsappPhone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Patient_Governorate = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    District = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Patient_Street = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Landmark = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    GpsLocation = table.Column<Point>(type: "geometry(Point,4326)", nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    OwnerPhone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    PurchasingManagerPhone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    WhatsappPhone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Governorate = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DistrictOrMarkaz = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Street = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    LocationPin = table.Column<Point>(type: "geometry(Point,4326)", nullable: true),
                    LicensePhoto = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    ReviewedByAdminId = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                    IsOwner = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true),
                    ParentPharmacyId = table.Column<Guid>(type: "uuid", nullable: true),
                    Warehouse_Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Warehouse_LicensePhoto = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    Warehouse_Governorate = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Warehouse_OwnerPhone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Warehouse_WhatsappPhone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Warehouse_IsActive = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                    SearchVisible = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true),
                    CanReceiveOrders = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true),
                    CreditPurchaseEnabled = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                    CommissionPercentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    MinOrderAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    SecurityStamp = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                    PhoneNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.CheckConstraint("CK_AspNetUsers_AccountType", "\"AccountType\" IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_AspNetUsers_AdminRole", "\"Role\" IN (1, 2, 3)");
                    table.CheckConstraint("CK_AspNetUsers_ApprovalStatus", "\"ApprovalStatus\" IN (1, 2, 3)");
                    table.CheckConstraint("CK_AspNetUsers_PatientRequiredFields", "\"UserType\" <> 'Patient' OR (\"Patient_WhatsappPhone\" IS NOT NULL AND length(trim(\"Patient_WhatsappPhone\")) > 0 AND \"Patient_Governorate\" IS NOT NULL AND length(trim(\"Patient_Governorate\")) > 0 AND \"District\" IS NOT NULL AND length(trim(\"District\")) > 0 AND \"Patient_Street\" IS NOT NULL AND length(trim(\"Patient_Street\")) > 0 AND \"Landmark\" IS NOT NULL AND length(trim(\"Landmark\")) > 0 AND \"GpsLocation\" IS NOT NULL AND ST_SRID(\"GpsLocation\") = 4326 AND ST_X(\"GpsLocation\") BETWEEN -180 AND 180 AND ST_Y(\"GpsLocation\") BETWEEN -90 AND 90)");
                    table.CheckConstraint("CK_AspNetUsers_PharmacyRequiredFields", "\"UserType\" <> 'Pharmacy' OR (\"Name\" IS NOT NULL AND length(trim(\"Name\")) > 0 AND \"OwnerPhone\" IS NOT NULL AND length(trim(\"OwnerPhone\")) > 0 AND \"PurchasingManagerPhone\" IS NOT NULL AND length(trim(\"PurchasingManagerPhone\")) > 0 AND \"WhatsappPhone\" IS NOT NULL AND length(trim(\"WhatsappPhone\")) > 0 AND \"Governorate\" IS NOT NULL AND length(trim(\"Governorate\")) > 0 AND \"DistrictOrMarkaz\" IS NOT NULL AND length(trim(\"DistrictOrMarkaz\")) > 0 AND \"Street\" IS NOT NULL AND length(trim(\"Street\")) > 0 AND \"LicensePhoto\" IS NOT NULL AND length(trim(\"LicensePhoto\")) > 0 AND \"LocationPin\" IS NOT NULL AND ST_SRID(\"LocationPin\") = 4326 AND ST_X(\"LocationPin\") BETWEEN -180 AND 180 AND ST_Y(\"LocationPin\") BETWEEN -90 AND 90 AND ((\"IsOwner\" = TRUE AND \"ParentPharmacyId\" IS NULL) OR (\"IsOwner\" = FALSE AND \"ParentPharmacyId\" IS NOT NULL)))");
                    table.CheckConstraint("CK_AspNetUsers_WarehouseCommissionPercentage", "\"CommissionPercentage\" BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_AspNetUsers_WarehouseMinOrderAmount", "\"MinOrderAmount\" >= 0");
                    table.ForeignKey(
                        name: "FK_AspNetUsers_AspNetUsers_ParentPharmacyId",
                        column: x => x.ParentPharmacyId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AspNetUsers_AspNetUsers_ReviewedByAdminId",
                        column: x => x.ReviewedByAdminId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    ProviderKey = table.Column<string>(type: "text", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Token = table.Column<string>(type: "text", nullable: false),
                    JwtId = table.Column<string>(type: "text", nullable: false),
                    IsUsed = table.Column<bool>(type: "boolean", nullable: false),
                    IsRevoked = table.Column<bool>(type: "boolean", nullable: false),
                    AddedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WarehouseServiceAreas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Polygon = table.Column<Polygon>(type: "geometry(Polygon,4326)", nullable: false),
                    ApprovedByAdminId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarehouseServiceAreas", x => x.Id);
                    table.CheckConstraint("CK_WarehouseServiceAreas_Polygon", "ST_SRID(\"Polygon\") = 4326 AND NOT ST_IsEmpty(\"Polygon\") AND ST_IsValid(\"Polygon\")");
                    table.ForeignKey(
                        name: "FK_WarehouseServiceAreas_AspNetUsers_ApprovedByAdminId",
                        column: x => x.ApprovedByAdminId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_WarehouseServiceAreas_AspNetUsers_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_ParentPharmacyId",
                table: "AspNetUsers",
                column: "ParentPharmacyId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_PhoneNumber",
                table: "AspNetUsers",
                column: "PhoneNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_PublicId",
                table: "AspNetUsers",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_ReviewedByAdminId",
                table: "AspNetUsers",
                column: "ReviewedByAdminId");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId",
                table: "RefreshTokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseServiceAreas_ApprovedByAdminId",
                table: "WarehouseServiceAreas",
                column: "ApprovedByAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseServiceAreas_WarehouseId",
                table: "WarehouseServiceAreas",
                column: "WarehouseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropTable(
                name: "WarehouseServiceAreas");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");
        }
    }
}

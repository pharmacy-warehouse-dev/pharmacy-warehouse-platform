using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PrescriptionRequestBroadcast : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Message = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ProcessingUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrescriptionRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientName = table.Column<string>(type: "character varying(201)", maxLength: 201, nullable: false),
                    PatientPhoneNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PatientGovernorate = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PatientDistrict = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    PatientStreet = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    PatientLandmark = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PatientLatitude = table.Column<double>(type: "double precision", nullable: false),
                    PatientLongitude = table.Column<double>(type: "double precision", nullable: false),
                    PrescriptionImagePath = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    WrittenNote = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExpiredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrescriptionRequests_AspNetUsers_PatientId",
                        column: x => x.PatientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WarehouseConnections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Mode = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    AgentVersion = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    LastHeartbeatAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastSyncAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DisconnectedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarehouseConnections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WarehouseConnections_AspNetUsers_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrescriptionRequestRecipients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PrescriptionRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    PharmacyId = table.Column<Guid>(type: "uuid", nullable: false),
                    DeliveredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SeenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionRequestRecipients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrescriptionRequestRecipients_AspNetUsers_PharmacyId",
                        column: x => x.PharmacyId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrescriptionRequestRecipients_PrescriptionRequests_Prescrip~",
                        column: x => x.PrescriptionRequestId,
                        principalTable: "PrescriptionRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrescriptionResponses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PrescriptionRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    PharmacyId = table.Column<Guid>(type: "uuid", nullable: false),
                    AvailabilityStatus = table.Column<int>(type: "integer", nullable: false),
                    Details = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    IsSelected = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionResponses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrescriptionResponses_AspNetUsers_PharmacyId",
                        column: x => x.PharmacyId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrescriptionResponses_PrescriptionRequests_PrescriptionRequ~",
                        column: x => x.PrescriptionRequestId,
                        principalTable: "PrescriptionRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ConnectionEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<int>(type: "integer", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Details = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConnectionEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConnectionEvents_WarehouseConnections_WarehouseConnectionId",
                        column: x => x.WarehouseConnectionId,
                        principalTable: "WarehouseConnections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrescriptionResponseItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PrescriptionResponseId = table.Column<Guid>(type: "uuid", nullable: false),
                    MedicineName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionResponseItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrescriptionResponseItems_PrescriptionResponses_Prescriptio~",
                        column: x => x.PrescriptionResponseId,
                        principalTable: "PrescriptionResponses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConnectionEvents_WarehouseConnectionId_OccurredAt",
                table: "ConnectionEvents",
                columns: new[] { "WarehouseConnectionId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_Type_SentAt_NextAttemptAt",
                table: "Notifications",
                columns: new[] { "Type", "SentAt", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_SentAt",
                table: "Notifications",
                columns: new[] { "UserId", "SentAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionRequestRecipients_PharmacyId_DeliveredAt",
                table: "PrescriptionRequestRecipients",
                columns: new[] { "PharmacyId", "DeliveredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionRequestRecipients_PrescriptionRequestId_Pharmac~",
                table: "PrescriptionRequestRecipients",
                columns: new[] { "PrescriptionRequestId", "PharmacyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionRequests_PatientId_Status_CreatedAt",
                table: "PrescriptionRequests",
                columns: new[] { "PatientId", "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionResponseItems_PrescriptionResponseId",
                table: "PrescriptionResponseItems",
                column: "PrescriptionResponseId");

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionResponses_PharmacyId",
                table: "PrescriptionResponses",
                column: "PharmacyId");

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionResponses_PrescriptionRequestId",
                table: "PrescriptionResponses",
                column: "PrescriptionRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseConnections_Status_LastHeartbeatAt",
                table: "WarehouseConnections",
                columns: new[] { "Status", "LastHeartbeatAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseConnections_WarehouseId",
                table: "WarehouseConnections",
                column: "WarehouseId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConnectionEvents");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "PrescriptionRequestRecipients");

            migrationBuilder.DropTable(
                name: "PrescriptionResponseItems");

            migrationBuilder.DropTable(
                name: "WarehouseConnections");

            migrationBuilder.DropTable(
                name: "PrescriptionResponses");

            migrationBuilder.DropTable(
                name: "PrescriptionRequests");
        }
    }
}

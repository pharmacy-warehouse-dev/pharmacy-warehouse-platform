using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations;

public partial class AddPharmacyOffers : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_PrescriptionResponses_PrescriptionRequestId",
            table: "PrescriptionResponses");

        migrationBuilder.AlterColumn<decimal>(
            name: "UnitPrice",
            table: "PrescriptionResponseItems",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: true,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2);

        migrationBuilder.AddColumn<bool>(
            name: "IsAvailable",
            table: "PrescriptionResponseItems",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.CreateIndex(
            name: "IX_PrescriptionResponses_PrescriptionRequestId_PharmacyId",
            table: "PrescriptionResponses",
            columns: new[] { "PrescriptionRequestId", "PharmacyId" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_PrescriptionResponses_PrescriptionRequestId_PharmacyId",
            table: "PrescriptionResponses");

        migrationBuilder.Sql("""
            UPDATE "PrescriptionResponseItems"
            SET "UnitPrice" = 0
            WHERE "UnitPrice" IS NULL;
            """);

        migrationBuilder.DropColumn(
            name: "IsAvailable",
            table: "PrescriptionResponseItems");

        migrationBuilder.AlterColumn<decimal>(
            name: "UnitPrice",
            table: "PrescriptionResponseItems",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2,
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_PrescriptionResponses_PrescriptionRequestId",
            table: "PrescriptionResponses",
            column: "PrescriptionRequestId");
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_warehouse_Infrastructure.Migrations;

public partial class UnifyOfferEnums : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE "PrescriptionResponses"
            SET "Status" = CASE
                WHEN "Status" = 1 THEN 1
                WHEN "Status" IN (2, 3) THEN 2
                WHEN "Status" IN (4, 5) THEN 3
                ELSE "Status"
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE "PrescriptionResponses"
            SET "Status" = CASE
                WHEN "Status" = 1 THEN 1
                WHEN "Status" = 2 THEN 3
                WHEN "Status" = 3 THEN 5
                ELSE "Status"
            END;
            """);
    }
}

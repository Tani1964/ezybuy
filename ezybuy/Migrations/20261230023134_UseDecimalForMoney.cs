using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ezybuy.Migrations;

/// <inheritdoc />
public partial class _20261230023134_UseDecimalForMoney : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<decimal>(
            name: "Price",
            table: "Products",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            oldClrType: typeof(float),
            oldType: "real");

        migrationBuilder.AlterColumn<decimal>(
            name: "Amount",
            table: "Payments",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            oldClrType: typeof(float),
            oldType: "real");

        migrationBuilder.AlterColumn<decimal>(
            name: "TotalAmount",
            table: "Orders",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            oldClrType: typeof(float),
            oldType: "real");

        migrationBuilder.AlterColumn<decimal>(
            name: "UnitPrice",
            table: "OrderItems",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            oldClrType: typeof(float),
            oldType: "real");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<float>(
            name: "Price",
            table: "Products",
            type: "real",
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2);

        migrationBuilder.AlterColumn<float>(
            name: "Amount",
            table: "Payments",
            type: "real",
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2);

        migrationBuilder.AlterColumn<float>(
            name: "TotalAmount",
            table: "Orders",
            type: "real",
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2);

        migrationBuilder.AlterColumn<float>(
            name: "UnitPrice",
            table: "OrderItems",
            type: "real",
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(18,2)",
            oldPrecision: 18,
            oldScale: 2);
    }
}

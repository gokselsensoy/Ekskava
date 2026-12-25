using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TruckPricesAndCustomAmounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "NormalBillingAmount",
                table: "WorkLogs",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "NormalDriverCost",
                table: "WorkLogs",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PricePerKg",
                table: "Machines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PricePerM3",
                table: "Machines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PricePerTrip",
                table: "Machines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            // Kamyonların tek fiyatı, seçili birimin (2 sefer, 3 m³, 4 kg) kendi sütununa taşınır; birimi seçilmemiş kamyon sefer sayılır.
            migrationBuilder.Sql(@"
                UPDATE ""Machines"" SET
                    ""PricePerTrip"" = CASE WHEN ""BillingUnit"" = 2 THEN ""DefaultHourlyBillingRate"" END,
                    ""PricePerM3"" = CASE WHEN ""BillingUnit"" = 3 THEN ""DefaultHourlyBillingRate"" END,
                    ""PricePerKg"" = CASE WHEN ""BillingUnit"" = 4 THEN ""DefaultHourlyBillingRate"" END,
                    ""DefaultHourlyBillingRate"" = NULL
                WHERE ""Type"" = 7 AND ""BillingUnit"" <> 1;
                UPDATE ""Machines"" SET ""BillingUnit"" = 2 WHERE ""Type"" = 7 AND ""BillingUnit"" = 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                UPDATE ""Machines"" SET ""DefaultHourlyBillingRate"" = CASE ""BillingUnit"" WHEN 2 THEN ""PricePerTrip"" WHEN 3 THEN ""PricePerM3"" ELSE ""PricePerKg"" END
                WHERE ""Type"" = 7 AND ""BillingUnit"" <> 1;");

            migrationBuilder.DropColumn(
                name: "NormalBillingAmount",
                table: "WorkLogs");

            migrationBuilder.DropColumn(
                name: "NormalDriverCost",
                table: "WorkLogs");

            migrationBuilder.DropColumn(
                name: "PricePerKg",
                table: "Machines");

            migrationBuilder.DropColumn(
                name: "PricePerM3",
                table: "Machines");

            migrationBuilder.DropColumn(
                name: "PricePerTrip",
                table: "Machines");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PaymentsBillingUnitsAndFuelPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "BillingHourlyRate",
                table: "WorkLogs",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BillingUnit",
                table: "WorkLogs",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "DieselPrice",
                table: "WorkLogs",
                type: "numeric(12,3)",
                precision: 12,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidAmount",
                table: "WorkLogs",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "WeightKg",
                table: "WorkLogs",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "DefaultHourlyBillingRate",
                table: "Machines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BillingUnit",
                table: "Machines",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "FuelPriceProvinceCode",
                table: "Companies",
                type: "integer",
                nullable: false,
                defaultValue: 34);

            migrationBuilder.CreateTable(
                name: "CustomerPayments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SiteId = table.Column<Guid>(type: "uuid", nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Method = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerPayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerPayments_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerPayments_Sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "Sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FuelPrices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    ProvinceCode = table.Column<int>(type: "integer", nullable: false),
                    Diesel = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    Gasoline = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FuelPrices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WorkLogPayments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    DriverPaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkLogId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkLogPayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkLogPayments_DriverPayments_DriverPaymentId",
                        column: x => x.DriverPaymentId,
                        principalTable: "DriverPayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_WorkLogPayments_WorkLogs_WorkLogId",
                        column: x => x.WorkLogId,
                        principalTable: "WorkLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Önceden rapor anında hesaplanan şantiye sefer fiyatı artık puantajın kendisinde: saatlik fiyatı olmayan sefer kayıtları çevrilir.
            migrationBuilder.Sql("""
                UPDATE "WorkLogs" w SET "BillingUnit" = 2, "BillingHourlyRate" = s."PricePerTrip", "BillingAmount" = round(w."TripCount" * s."PricePerTrip", 2)
                FROM "Sites" s
                WHERE s."Id" = w."SiteId" AND s."PricePerTrip" > 0 AND w."TripCount" > 0 AND w."BillingHourlyRate" IS NULL
                """);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerPayments_CompanyId_Date",
                table: "CustomerPayments",
                columns: new[] { "CompanyId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerPayments_CustomerId",
                table: "CustomerPayments",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerPayments_SiteId",
                table: "CustomerPayments",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_FuelPrices_ProvinceCode_Date",
                table: "FuelPrices",
                columns: new[] { "ProvinceCode", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkLogPayments_DriverPaymentId_WorkLogId",
                table: "WorkLogPayments",
                columns: new[] { "DriverPaymentId", "WorkLogId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkLogPayments_WorkLogId",
                table: "WorkLogPayments",
                column: "WorkLogId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerPayments");

            migrationBuilder.DropTable(
                name: "FuelPrices");

            migrationBuilder.DropTable(
                name: "WorkLogPayments");

            migrationBuilder.DropColumn(
                name: "BillingUnit",
                table: "WorkLogs");

            migrationBuilder.DropColumn(
                name: "DieselPrice",
                table: "WorkLogs");

            migrationBuilder.DropColumn(
                name: "PaidAmount",
                table: "WorkLogs");

            migrationBuilder.DropColumn(
                name: "WeightKg",
                table: "WorkLogs");

            migrationBuilder.DropColumn(
                name: "BillingUnit",
                table: "Machines");

            migrationBuilder.DropColumn(
                name: "FuelPriceProvinceCode",
                table: "Companies");

            migrationBuilder.AlterColumn<decimal>(
                name: "BillingHourlyRate",
                table: "WorkLogs",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "DefaultHourlyBillingRate",
                table: "Machines",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DriverSettlements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SettlementId",
                table: "WorkLogs",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SettlementId",
                table: "FuelEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SettlementId",
                table: "Expenses",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSettlementEntry",
                table: "DriverPayments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SettlementId",
                table: "DriverPayments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DriverSettlements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    DriverId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodTo = table.Column<DateOnly>(type: "date", nullable: false),
                    PaidDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Method = table.Column<int>(type: "integer", nullable: false),
                    WorkLogCount = table.Column<int>(type: "integer", nullable: false),
                    WorkDays = table.Column<int>(type: "integer", nullable: false),
                    WorkHours = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    WorkAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    SalaryAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ReimbursementAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    BonusAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DeductedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ExtraAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ExtraReason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    PaidAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_DriverSettlements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DriverSettlements_Drivers_DriverId",
                        column: x => x.DriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkLogs_SettlementId",
                table: "WorkLogs",
                column: "SettlementId");

            migrationBuilder.CreateIndex(
                name: "IX_FuelEntries_SettlementId",
                table: "FuelEntries",
                column: "SettlementId");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_SettlementId",
                table: "Expenses",
                column: "SettlementId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverPayments_SettlementId",
                table: "DriverPayments",
                column: "SettlementId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverSettlements_CompanyId_PaidDate",
                table: "DriverSettlements",
                columns: new[] { "CompanyId", "PaidDate" });

            migrationBuilder.CreateIndex(
                name: "IX_DriverSettlements_DriverId_PeriodTo",
                table: "DriverSettlements",
                columns: new[] { "DriverId", "PeriodTo" });

            migrationBuilder.AddForeignKey(
                name: "FK_DriverPayments_DriverSettlements_SettlementId",
                table: "DriverPayments",
                column: "SettlementId",
                principalTable: "DriverSettlements",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Expenses_DriverSettlements_SettlementId",
                table: "Expenses",
                column: "SettlementId",
                principalTable: "DriverSettlements",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FuelEntries_DriverSettlements_SettlementId",
                table: "FuelEntries",
                column: "SettlementId",
                principalTable: "DriverSettlements",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkLogs_DriverSettlements_SettlementId",
                table: "WorkLogs",
                column: "SettlementId",
                principalTable: "DriverSettlements",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DriverPayments_DriverSettlements_SettlementId",
                table: "DriverPayments");

            migrationBuilder.DropForeignKey(
                name: "FK_Expenses_DriverSettlements_SettlementId",
                table: "Expenses");

            migrationBuilder.DropForeignKey(
                name: "FK_FuelEntries_DriverSettlements_SettlementId",
                table: "FuelEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkLogs_DriverSettlements_SettlementId",
                table: "WorkLogs");

            migrationBuilder.DropTable(
                name: "DriverSettlements");

            migrationBuilder.DropIndex(
                name: "IX_WorkLogs_SettlementId",
                table: "WorkLogs");

            migrationBuilder.DropIndex(
                name: "IX_FuelEntries_SettlementId",
                table: "FuelEntries");

            migrationBuilder.DropIndex(
                name: "IX_Expenses_SettlementId",
                table: "Expenses");

            migrationBuilder.DropIndex(
                name: "IX_DriverPayments_SettlementId",
                table: "DriverPayments");

            migrationBuilder.DropColumn(
                name: "SettlementId",
                table: "WorkLogs");

            migrationBuilder.DropColumn(
                name: "SettlementId",
                table: "FuelEntries");

            migrationBuilder.DropColumn(
                name: "SettlementId",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "IsSettlementEntry",
                table: "DriverPayments");

            migrationBuilder.DropColumn(
                name: "SettlementId",
                table: "DriverPayments");
        }
    }
}

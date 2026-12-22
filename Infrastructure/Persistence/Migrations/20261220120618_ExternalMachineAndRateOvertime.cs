using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExternalMachineAndRateOvertime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalMachine",
                table: "WorkLogs",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPayManual",
                table: "WorkLogs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "OvertimeEnabled",
                table: "DriverRates",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "StandardDailyHours",
                table: "DriverRates",
                type: "numeric(4,2)",
                precision: 4,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExternalMachine",
                table: "WorkLogs");

            migrationBuilder.DropColumn(
                name: "IsPayManual",
                table: "WorkLogs");

            migrationBuilder.DropColumn(
                name: "OvertimeEnabled",
                table: "DriverRates");

            migrationBuilder.DropColumn(
                name: "StandardDailyHours",
                table: "DriverRates");
        }
    }
}

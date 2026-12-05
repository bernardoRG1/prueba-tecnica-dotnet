using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropertyManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddLeaseEndDateAndRequestPriority : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Priority",
                table: "MaintenanceRequests",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Media");

            migrationBuilder.AlterColumn<DateTime>(
                name: "EndDate",
                table: "Leases",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MaintenanceRequests_ClosedAt",
                table: "MaintenanceRequests",
                sql: "([Status] = 'Cerrada' AND [ClosedAt] IS NOT NULL) OR ([Status] <> 'Cerrada' AND [ClosedAt] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MaintenanceRequests_Priority",
                table: "MaintenanceRequests",
                sql: "[Priority] IN ('Baja', 'Media', 'Alta')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MaintenanceRequests_Status",
                table: "MaintenanceRequests",
                sql: "[Status] IN ('Abierta', 'Asignada', 'EnProgreso', 'Cerrada', 'Cancelada')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_MaintenanceRequests_ClosedAt",
                table: "MaintenanceRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MaintenanceRequests_Priority",
                table: "MaintenanceRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MaintenanceRequests_Status",
                table: "MaintenanceRequests");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "MaintenanceRequests");

            migrationBuilder.AlterColumn<DateTime>(
                name: "EndDate",
                table: "Leases",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);
        }
    }
}

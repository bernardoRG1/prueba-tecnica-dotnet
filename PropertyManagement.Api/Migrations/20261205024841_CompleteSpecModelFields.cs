using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropertyManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class CompleteSpecModelFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_MaintenanceRequests_Priority",
                table: "MaintenanceRequests");

            migrationBuilder.DropIndex(
                name: "IX_Leases_TenantId",
                table: "Leases");

            migrationBuilder.DropIndex(
                name: "IX_Leases_UnitId",
                table: "Leases");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Leases");

            migrationBuilder.AddColumn<int>(
                name: "Floor",
                table: "Units",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "Units",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Departamento");

            migrationBuilder.AddColumn<string>(
                name: "Specialty",
                table: "Technicians",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "General");

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "MaintenanceRequests",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "General");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Units_Floor",
                table: "Units",
                sql: "[Floor] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Units_Type",
                table: "Units",
                sql: "[Type] IN (N'Departamento', N'Local')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Technicians_Specialty",
                table: "Technicians",
                sql: "[Specialty] IN (N'Plomería', N'Electricidad', N'General')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MaintenanceRequests_Category",
                table: "MaintenanceRequests",
                sql: "[Category] IN (N'Plomería', N'Electricidad', N'General')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MaintenanceRequests_Priority",
                table: "MaintenanceRequests",
                sql: "[Priority] IN ('Baja', 'Media', 'Alta', 'Urgente')");

            migrationBuilder.CreateIndex(
                name: "IX_Leases_TenantId_StartDate",
                table: "Leases",
                columns: new[] { "TenantId", "StartDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Leases_UnitId_StartDate_EndDate",
                table: "Leases",
                columns: new[] { "UnitId", "StartDate", "EndDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Units_Floor",
                table: "Units");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Units_Type",
                table: "Units");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Technicians_Specialty",
                table: "Technicians");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MaintenanceRequests_Category",
                table: "MaintenanceRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MaintenanceRequests_Priority",
                table: "MaintenanceRequests");

            migrationBuilder.DropIndex(
                name: "IX_Leases_TenantId_StartDate",
                table: "Leases");

            migrationBuilder.DropIndex(
                name: "IX_Leases_UnitId_StartDate_EndDate",
                table: "Leases");

            migrationBuilder.DropColumn(
                name: "Floor",
                table: "Units");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Units");

            migrationBuilder.DropColumn(
                name: "Specialty",
                table: "Technicians");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "MaintenanceRequests");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Leases",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_MaintenanceRequests_Priority",
                table: "MaintenanceRequests",
                sql: "[Priority] IN ('Baja', 'Media', 'Alta')");

            migrationBuilder.CreateIndex(
                name: "IX_Leases_TenantId",
                table: "Leases",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Leases_UnitId",
                table: "Leases",
                column: "UnitId",
                unique: true,
                filter: "[IsActive] = 1");
        }
    }
}

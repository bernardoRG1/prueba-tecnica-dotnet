using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropertyManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddReportIndexesAndPropertiesSummaryProcedure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Visits_TechnicianId",
                table: "Visits");

            migrationBuilder.DropIndex(
                name: "IX_MaintenanceRequests_TechnicianId",
                table: "MaintenanceRequests");

            migrationBuilder.CreateIndex(
                name: "IX_Visits_TechnicianId_VisitDate",
                table: "Visits",
                columns: new[] { "TechnicianId", "VisitDate" })
                .Annotation("SqlServer:Include", new[] { "Cost" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRequests_CreatedAt",
                table: "MaintenanceRequests",
                column: "CreatedAt")
                .Annotation("SqlServer:Include", new[] { "Status", "UnitId", "ClosedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRequests_TechnicianId_Status",
                table: "MaintenanceRequests",
                columns: new[] { "TechnicianId", "Status" });

            // Las solicitudes y las visitas se resumen por separado para no contar una solicitud una vez por cada visita.
            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE [dbo].[usp_PropertiesSummary]
                    @From DATETIME2,
                    @To   DATETIME2
                AS
                BEGIN
                    SET NOCOUNT ON;

                    WITH [Req] AS (
                        SELECT
                            [U].[PropertyId],
                            SUM(CASE WHEN [R].[Status] IN (N'Abierta', N'Asignada', N'EnProgreso') THEN 1 ELSE 0 END) AS [OpenRequests],
                            SUM(CASE WHEN [R].[Status] = N'Cerrada' THEN 1 ELSE 0 END) AS [ClosedRequests],
                            AVG(CASE WHEN [R].[Status] = N'Cerrada'
                                     THEN DATEDIFF(MINUTE, [R].[CreatedAt], [R].[ClosedAt]) / 60.0 END) AS [AvgResolutionHours]
                        FROM [dbo].[MaintenanceRequests] AS [R]
                        INNER JOIN [dbo].[Units] AS [U] ON [U].[Id] = [R].[UnitId]
                        WHERE [R].[CreatedAt] >= @From AND [R].[CreatedAt] < @To
                        GROUP BY [U].[PropertyId]
                    ),
                    [Cost] AS (
                        SELECT
                            [U].[PropertyId],
                            SUM([V].[Cost]) AS [TotalVisitCost]
                        FROM [dbo].[Visits] AS [V]
                        INNER JOIN [dbo].[MaintenanceRequests] AS [R] ON [R].[Id] = [V].[MaintenanceRequestId]
                        INNER JOIN [dbo].[Units] AS [U] ON [U].[Id] = [R].[UnitId]
                        WHERE [V].[VisitDate] >= @From AND [V].[VisitDate] < @To
                        GROUP BY [U].[PropertyId]
                    )
                    SELECT
                        [P].[Id] AS [PropertyId],
                        [P].[Name] AS [PropertyName],
                        ISNULL([Req].[OpenRequests], 0) AS [OpenRequests],
                        ISNULL([Req].[ClosedRequests], 0) AS [ClosedRequests],
                        CAST(ROUND([Req].[AvgResolutionHours], 2) AS DECIMAL(12, 2)) AS [AvgResolutionHours],
                        CAST(ISNULL([Cost].[TotalVisitCost], 0) AS DECIMAL(14, 2)) AS [TotalVisitCost]
                    FROM [dbo].[Properties] AS [P]
                    LEFT JOIN [Req] ON [Req].[PropertyId] = [P].[Id]
                    LEFT JOIN [Cost] ON [Cost].[PropertyId] = [P].[Id]
                    ORDER BY [P].[Name];
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[usp_PropertiesSummary];");

            migrationBuilder.DropIndex(
                name: "IX_Visits_TechnicianId_VisitDate",
                table: "Visits");

            migrationBuilder.DropIndex(
                name: "IX_MaintenanceRequests_CreatedAt",
                table: "MaintenanceRequests");

            migrationBuilder.DropIndex(
                name: "IX_MaintenanceRequests_TechnicianId_Status",
                table: "MaintenanceRequests");

            migrationBuilder.CreateIndex(
                name: "IX_Visits_TechnicianId",
                table: "Visits",
                column: "TechnicianId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRequests_TechnicianId",
                table: "MaintenanceRequests",
                column: "TechnicianId");
        }
    }
}

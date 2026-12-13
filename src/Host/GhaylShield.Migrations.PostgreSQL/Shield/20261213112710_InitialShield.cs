using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GhaylShield.Migrations.PostgreSQL.Shield;

/// <inheritdoc />
public partial class _20261213112710_InitialShield : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "shield");

        migrationBuilder.CreateTable(
            name: "Downloads",
            schema: "shield",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<string>(type: "text", nullable: false),
                Actor = table.Column<Guid>(type: "uuid", nullable: false),
                At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Rows = table.Column<int>(type: "integer", nullable: false),
                Filters = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Downloads", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Risks",
            schema: "shield",
            columns: table => new
            {
                TenantId = table.Column<string>(type: "text", nullable: false),
                UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                RiskCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Title = table.Column<string>(type: "text", nullable: false),
                PrimaryCode = table.Column<string>(type: "text", nullable: false),
                AcceptedUntil = table.Column<DateOnly>(type: "date", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Risks", x => new { x.TenantId, x.UnitId, x.RiskCode });
            });

        migrationBuilder.CreateTable(
            name: "Records",
            schema: "shield",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<string>(type: "text", nullable: false),
                UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                Owner = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                ReviewDue = table.Column<DateOnly>(type: "date", nullable: true),
                TaskDue = table.Column<DateOnly>(type: "date", nullable: true),
                RiskCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Version = table.Column<int>(type: "integer", nullable: false),
                Payload = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Records", x => x.Id);
                table.ForeignKey(
                    name: "FK_Records_Risks_TenantId_UnitId_RiskCode",
                    columns: x => new { x.TenantId, x.UnitId, x.RiskCode },
                    principalSchema: "shield",
                    principalTable: "Risks",
                    principalColumns: new[] { "TenantId", "UnitId", "RiskCode" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Activity",
            schema: "shield",
            columns: table => new
            {
                EntryId = table.Column<Guid>(type: "uuid", nullable: false),
                Revision = table.Column<int>(type: "integer", nullable: false),
                TenantId = table.Column<string>(type: "text", nullable: false),
                Payload = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Activity", x => new { x.EntryId, x.Revision });
                table.ForeignKey(
                    name: "FK_Activity_Records_EntryId",
                    column: x => x.EntryId,
                    principalSchema: "shield",
                    principalTable: "Records",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Records_TenantId_UnitId_Code",
            schema: "shield",
            table: "Records",
            columns: new[] { "TenantId", "UnitId", "Code" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Records_TenantId_UnitId_RiskCode",
            schema: "shield",
            table: "Records",
            columns: new[] { "TenantId", "UnitId", "RiskCode" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Activity",
            schema: "shield");

        migrationBuilder.DropTable(
            name: "Downloads",
            schema: "shield");

        migrationBuilder.DropTable(
            name: "Records",
            schema: "shield");

        migrationBuilder.DropTable(
            name: "Risks",
            schema: "shield");
    }
}

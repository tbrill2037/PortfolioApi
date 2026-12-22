using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddApiRequestMetrics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApiRequestMetrics",
                columns: table => new
                {
                    TimeBucketUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Route = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Method = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    StatusCode = table.Column<int>(type: "integer", nullable: false),
                    RequestCount = table.Column<long>(type: "bigint", nullable: false),
                    TotalDurationMs = table.Column<double>(type: "double precision", nullable: false),
                    MinDurationMs = table.Column<double>(type: "double precision", nullable: false),
                    MaxDurationMs = table.Column<double>(type: "double precision", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiRequestMetrics", x => new
                    {
                        x.TimeBucketUtc,
                        x.Route,
                        x.Method,
                        x.StatusCode,
                    });
                }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ApiRequestMetrics");
        }
    }
}

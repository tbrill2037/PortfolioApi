using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddEntityAuditTimestamps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ModifiedUtc",
                table: "EmailMessages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ModifiedUtc",
                table: "EmailCampaigns",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProcessingLockToken",
                table: "EmailCampaigns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ProcessingLockUntilUtc",
                table: "EmailCampaigns",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TemplateData",
                table: "EmailCampaigns",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ModifiedUtc",
                table: "EmailMessages");

            migrationBuilder.DropColumn(
                name: "ModifiedUtc",
                table: "EmailCampaigns");

            migrationBuilder.DropColumn(
                name: "ProcessingLockToken",
                table: "EmailCampaigns");

            migrationBuilder.DropColumn(
                name: "ProcessingLockUntilUtc",
                table: "EmailCampaigns");

            migrationBuilder.DropColumn(
                name: "TemplateData",
                table: "EmailCampaigns");
        }
    }
}

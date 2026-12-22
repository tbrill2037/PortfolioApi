using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailMarketingCampaignsAndPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_EmailEvents_ProviderMessageId_EventType", table: "EmailEvents");

            migrationBuilder.CreateTable(
                name: "EmailCampaigns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    TemplateKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ScheduledUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailCampaigns", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "EmailSuppressions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NormalizedEmailAddress = table.Column<string>(
                        type: "character varying(320)",
                        maxLength: 320,
                        nullable: false
                    ),
                    Reason = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProviderMessageId = table.Column<string>(type: "text", nullable: true),
                    Details = table.Column<string>(type: "text", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailSuppressions", x => x.Id);
                }
            );

            migrationBuilder.CreateTable(
                name: "UserEmailPreferences",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "text", nullable: false),
                    MarketingOptIn = table.Column<bool>(type: "boolean", nullable: false),
                    OptedInUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UnsubscribedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserEmailPreferences", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_UserEmailPreferences_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "EmailCampaignRecipients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    EmailAddress = table.Column<string>(type: "text", nullable: false),
                    RecipientName = table.Column<string>(type: "text", nullable: false),
                    EmailMessageId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    QueuedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailCampaignRecipients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmailCampaignRecipients_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_EmailCampaignRecipients_EmailCampaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "EmailCampaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_EmailCampaignRecipients_EmailMessages_EmailMessageId",
                        column: x => x.EmailMessageId,
                        principalTable: "EmailMessages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "EmailConsentHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: true),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ConsentVersion = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    IpAddress = table.Column<string>(type: "text", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailConsentHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmailConsentHistory_UserEmailPreferences_UserId",
                        column: x => x.UserId,
                        principalTable: "UserEmailPreferences",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "UserEmailCategoryPreferences",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    IsOptedIn = table.Column<bool>(type: "boolean", nullable: false),
                    OptedInUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UnsubscribedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserEmailCategoryPreferences", x => new { x.UserId, x.Category });
                    table.ForeignKey(
                        name: "FK_UserEmailCategoryPreferences_UserEmailPreferences_UserId",
                        column: x => x.UserId,
                        principalTable: "UserEmailPreferences",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_EmailMessages_CampaignId",
                table: "EmailMessages",
                column: "CampaignId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_EmailEvents_TransportMessageId",
                table: "EmailEvents",
                column: "TransportMessageId",
                unique: true,
                filter: "\"TransportMessageId\" IS NOT NULL"
            );

            migrationBuilder.CreateIndex(
                name: "IX_EmailCampaignRecipients_CampaignId_Status",
                table: "EmailCampaignRecipients",
                columns: new[] { "CampaignId", "Status" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_EmailCampaignRecipients_CampaignId_UserId",
                table: "EmailCampaignRecipients",
                columns: new[] { "CampaignId", "UserId" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_EmailCampaignRecipients_EmailMessageId",
                table: "EmailCampaignRecipients",
                column: "EmailMessageId",
                unique: true,
                filter: "\"EmailMessageId\" IS NOT NULL"
            );

            migrationBuilder.CreateIndex(
                name: "IX_EmailCampaignRecipients_UserId",
                table: "EmailCampaignRecipients",
                column: "UserId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_EmailConsentHistory_UserId_CreatedUtc",
                table: "EmailConsentHistory",
                columns: new[] { "UserId", "CreatedUtc" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_EmailSuppressions_NormalizedEmailAddress_Reason",
                table: "EmailSuppressions",
                columns: new[] { "NormalizedEmailAddress", "Reason" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_UserEmailCategoryPreferences_Category_IsOptedIn",
                table: "UserEmailCategoryPreferences",
                columns: new[] { "Category", "IsOptedIn" }
            );

            migrationBuilder.AddForeignKey(
                name: "FK_EmailMessages_EmailCampaigns_CampaignId",
                table: "EmailMessages",
                column: "CampaignId",
                principalTable: "EmailCampaigns",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_EmailMessages_EmailCampaigns_CampaignId", table: "EmailMessages");

            migrationBuilder.DropTable(name: "EmailCampaignRecipients");

            migrationBuilder.DropTable(name: "EmailConsentHistory");

            migrationBuilder.DropTable(name: "EmailSuppressions");

            migrationBuilder.DropTable(name: "UserEmailCategoryPreferences");

            migrationBuilder.DropTable(name: "EmailCampaigns");

            migrationBuilder.DropTable(name: "UserEmailPreferences");

            migrationBuilder.DropIndex(name: "IX_EmailMessages_CampaignId", table: "EmailMessages");

            migrationBuilder.DropIndex(name: "IX_EmailEvents_TransportMessageId", table: "EmailEvents");

            migrationBuilder.CreateIndex(
                name: "IX_EmailEvents_ProviderMessageId_EventType",
                table: "EmailEvents",
                columns: new[] { "ProviderMessageId", "EventType" },
                unique: true
            );
        }
    }
}

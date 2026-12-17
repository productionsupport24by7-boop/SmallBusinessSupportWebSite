using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SupportOps.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSprintFourFiveTicketFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Tickets",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateTable(
                name: "CustomerInvitations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    InvitedByUserId = table.Column<int>(type: "int", nullable: false),
                    AcceptedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AcceptedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RevokedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerInvitations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerInvitations_AspNetUsers_AcceptedByUserId",
                        column: x => x.AcceptedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerInvitations_AspNetUsers_InvitedByUserId",
                        column: x => x.InvitedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerInvitations_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServiceAgreements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SupportHours = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceAgreements", x => x.Id);
                    table.CheckConstraint("CK_ServiceAgreements_Status", "[Status] IN ('Draft', 'Active', 'Expired', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_ServiceAgreements_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_OrganizationId_AssignedToUserId_CreatedOn",
                table: "Tickets",
                columns: new[] { "OrganizationId", "AssignedToUserId", "CreatedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_OrganizationId_Category_CreatedOn",
                table: "Tickets",
                columns: new[] { "OrganizationId", "Category", "CreatedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_OrganizationId_Priority_CreatedOn",
                table: "Tickets",
                columns: new[] { "OrganizationId", "Priority", "CreatedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_OrganizationId_Status_CreatedOn",
                table: "Tickets",
                columns: new[] { "OrganizationId", "Status", "CreatedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvitations_AcceptedByUserId",
                table: "CustomerInvitations",
                column: "AcceptedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvitations_InvitedByUserId",
                table: "CustomerInvitations",
                column: "InvitedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvitations_OrganizationId_NormalizedEmail_ExpiresOn",
                table: "CustomerInvitations",
                columns: new[] { "OrganizationId", "NormalizedEmail", "ExpiresOn" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvitations_TokenHash",
                table: "CustomerInvitations",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceAgreements_OrganizationId_Status",
                table: "ServiceAgreements",
                columns: new[] { "OrganizationId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerInvitations");

            migrationBuilder.DropTable(
                name: "ServiceAgreements");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_OrganizationId_AssignedToUserId_CreatedOn",
                table: "Tickets");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_OrganizationId_Category_CreatedOn",
                table: "Tickets");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_OrganizationId_Priority_CreatedOn",
                table: "Tickets");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_OrganizationId_Status_CreatedOn",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Tickets");
        }
    }
}

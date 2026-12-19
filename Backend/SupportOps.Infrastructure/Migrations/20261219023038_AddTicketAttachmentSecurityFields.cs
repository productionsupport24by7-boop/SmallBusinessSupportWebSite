using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SupportOps.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketAttachmentSecurityFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedOn",
                table: "TicketAttachments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "TicketAttachments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "TicketAttachments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScanStatus",
                table: "TicketAttachments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Pending");

            migrationBuilder.Sql(
                """
                UPDATE attachments
                SET attachments.OrganizationId = tickets.OrganizationId
                FROM TicketAttachments AS attachments
                INNER JOIN Tickets AS tickets ON tickets.Id = attachments.TicketId
                WHERE tickets.OrganizationId IS NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_TicketAttachments_OrganizationId_IsDeleted",
                table: "TicketAttachments",
                columns: new[] { "OrganizationId", "IsDeleted" });

            migrationBuilder.AddForeignKey(
                name: "FK_TicketAttachments_Organizations_OrganizationId",
                table: "TicketAttachments",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TicketAttachments_Organizations_OrganizationId",
                table: "TicketAttachments");

            migrationBuilder.DropIndex(
                name: "IX_TicketAttachments_OrganizationId_IsDeleted",
                table: "TicketAttachments");

            migrationBuilder.DropColumn(
                name: "DeletedOn",
                table: "TicketAttachments");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "TicketAttachments");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "TicketAttachments");

            migrationBuilder.DropColumn(
                name: "ScanStatus",
                table: "TicketAttachments");
        }
    }
}

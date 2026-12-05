using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyTree.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FamilyTimeZoneAndBirthdayOccurrences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "OccurrenceDate",
                table: "Notifications",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "Families",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "UTC");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_NotificationType_RelatedEntityId_OccurrenceDate",
                table: "Notifications",
                columns: new[] { "UserId", "NotificationType", "RelatedEntityId", "OccurrenceDate" },
                unique: true,
                filter: "[RelatedEntityId] IS NOT NULL AND [OccurrenceDate] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId_NotificationType_RelatedEntityId_OccurrenceDate",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "OccurrenceDate",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "Families");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyTree.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedPlatformUserRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "RoleId", "CreatedBy", "CreatedDate", "DeletionBatchId", "Description", "ModifiedBy", "Name", "UpdatedDate" },
                values: new object[] { new Guid("e64b7e57-9845-4bab-9ff6-5a2103b1a14c"), null, new DateTime(2026, 6, 21, 5, 51, 22, 38, DateTimeKind.Utc).AddTicks(4142), null, "Standard platform user role", null, "User", null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: new Guid("e64b7e57-9845-4bab-9ff6-5a2103b1a14c"));
        }
    }
}

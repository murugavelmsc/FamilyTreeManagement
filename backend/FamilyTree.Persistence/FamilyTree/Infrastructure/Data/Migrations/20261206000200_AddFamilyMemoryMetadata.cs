using FamilyTree.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyTree.Persistence.FamilyTree.Infrastructure.Data.Migrations;

[DbContext(typeof(FamilyTreeDbContext))]
[Migration("20261206000200_AddFamilyMemoryMetadata")]
public sealed class AddFamilyMemoryMetadata : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AlbumName", table: "Media", type: "nvarchar(150)", maxLength: 150, nullable: true);
        migrationBuilder.AddColumn<DateTime>(
            name: "CapturedDate", table: "Media", type: "datetime2", nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "LocationName", table: "Media", type: "nvarchar(200)", maxLength: 200, nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "Tags", table: "Media", type: "nvarchar(500)", maxLength: 500, nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "AlbumName", table: "Media");
        migrationBuilder.DropColumn(name: "CapturedDate", table: "Media");
        migrationBuilder.DropColumn(name: "LocationName", table: "Media");
        migrationBuilder.DropColumn(name: "Tags", table: "Media");
    }
}

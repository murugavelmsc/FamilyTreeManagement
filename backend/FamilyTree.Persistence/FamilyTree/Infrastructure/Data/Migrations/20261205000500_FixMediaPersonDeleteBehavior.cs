using FamilyTree.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyTree.Persistence.FamilyTree.Infrastructure.Data.Migrations;

[DbContext(typeof(FamilyTreeDbContext))]
[Migration("20261205000500_FixMediaPersonDeleteBehavior")]
public sealed class FixMediaPersonDeleteBehavior : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Media_Persons_PersonId",
            table: "Media");

        migrationBuilder.AddForeignKey(
            name: "FK_Media_Persons_PersonId",
            table: "Media",
            column: "PersonId",
            principalTable: "Persons",
            principalColumn: "Id",
            onDelete: ReferentialAction.NoAction);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Media_Persons_PersonId",
            table: "Media");

        migrationBuilder.AddForeignKey(
            name: "FK_Media_Persons_PersonId",
            table: "Media",
            column: "PersonId",
            principalTable: "Persons",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }
}

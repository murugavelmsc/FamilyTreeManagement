using FamilyTree.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyTree.Persistence.FamilyTree.Infrastructure.Data.Migrations;

[DbContext(typeof(FamilyTreeDbContext))]
[Migration("20261205000600_FixFamilyCascadePaths")]
public sealed class FixFamilyCascadePaths : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_PersonFamilyMemberships_Persons_PersonId", "PersonFamilyMemberships");
        migrationBuilder.AddForeignKey(
            name: "FK_PersonFamilyMemberships_Persons_PersonId",
            table: "PersonFamilyMemberships",
            column: "PersonId",
            principalTable: "Persons",
            principalColumn: "Id",
            onDelete: ReferentialAction.NoAction);

        migrationBuilder.DropForeignKey("FK_Locations_Persons_PersonId", "Locations");
        migrationBuilder.AddForeignKey(
            name: "FK_Locations_Persons_PersonId",
            table: "Locations",
            column: "PersonId",
            principalTable: "Persons",
            principalColumn: "Id",
            onDelete: ReferentialAction.NoAction);

        migrationBuilder.DropForeignKey("FK_FamilyEvents_Locations_LocationId", "FamilyEvents");
        migrationBuilder.AddForeignKey(
            name: "FK_FamilyEvents_Locations_LocationId",
            table: "FamilyEvents",
            column: "LocationId",
            principalTable: "Locations",
            principalColumn: "Id",
            onDelete: ReferentialAction.NoAction);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_FamilyEvents_Locations_LocationId", "FamilyEvents");
        migrationBuilder.AddForeignKey(
            name: "FK_FamilyEvents_Locations_LocationId",
            table: "FamilyEvents",
            column: "LocationId",
            principalTable: "Locations",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.DropForeignKey("FK_Locations_Persons_PersonId", "Locations");
        migrationBuilder.AddForeignKey(
            name: "FK_Locations_Persons_PersonId",
            table: "Locations",
            column: "PersonId",
            principalTable: "Persons",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.DropForeignKey("FK_PersonFamilyMemberships_Persons_PersonId", "PersonFamilyMemberships");
        migrationBuilder.AddForeignKey(
            name: "FK_PersonFamilyMemberships_Persons_PersonId",
            table: "PersonFamilyMemberships",
            column: "PersonId",
            principalTable: "Persons",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}

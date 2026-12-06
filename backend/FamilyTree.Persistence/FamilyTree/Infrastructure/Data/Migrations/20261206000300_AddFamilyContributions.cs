using FamilyTree.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyTree.Persistence.FamilyTree.Infrastructure.Data.Migrations;

[DbContext(typeof(FamilyTreeDbContext))]
[Migration("20261206000300_AddFamilyContributions")]
public sealed class AddFamilyContributions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "FamilyContributions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SubmittedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProposalType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ProposedData = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                ReviewNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                DeletionBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_FamilyContributions", x => x.Id));

        migrationBuilder.CreateIndex("IX_FamilyContributions_FamilyId_Status_SubmittedAt",
            "FamilyContributions", new[] { "FamilyId", "Status", "SubmittedAt" });
        migrationBuilder.CreateIndex("IX_FamilyContributions_SubmittedByUserId",
            "FamilyContributions", "SubmittedByUserId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "FamilyContributions");
    }
}

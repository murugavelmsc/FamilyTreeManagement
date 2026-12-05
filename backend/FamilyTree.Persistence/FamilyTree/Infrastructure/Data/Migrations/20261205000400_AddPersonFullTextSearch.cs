using FamilyTree.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyTree.Persistence.FamilyTree.Infrastructure.Data.Migrations;

[DbContext(typeof(FamilyTreeDbContext))]
[Migration("20261205000400_AddPersonFullTextSearch")]
public sealed class AddPersonFullTextSearch : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            BEGIN TRY
                IF FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1
                    EXEC sys.sp_executesql N'
                        IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N''FamilyTreeSearchCatalog'')
                            CREATE FULLTEXT CATALOG [FamilyTreeSearchCatalog];

                        IF NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N''dbo.Persons''))
                            CREATE FULLTEXT INDEX ON [dbo].[Persons]
                            (
                                [FirstName] LANGUAGE 1033,
                                [MiddleName] LANGUAGE 1033,
                                [LastName] LANGUAGE 1033,
                                [Biography] LANGUAGE 1033,
                                [Occupation] LANGUAGE 1033,
                                [Education] LANGUAGE 1033
                            )
                            KEY INDEX [PK_Persons]
                            ON [FamilyTreeSearchCatalog]
                            WITH CHANGE_TRACKING AUTO;';
            END TRY
            BEGIN CATCH
                IF ERROR_MESSAGE() NOT LIKE N'%Full-Text Search is not installed%'
                    THROW;
                PRINT N'SQL Server Full-Text Search is unavailable; using relational search instead.';
            END CATCH
            """, suppressTransaction: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            BEGIN TRY
                IF FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1
                    EXEC sys.sp_executesql N'
                        IF EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N''dbo.Persons''))
                            DROP FULLTEXT INDEX ON [dbo].[Persons];

                        IF EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N''FamilyTreeSearchCatalog'')
                            DROP FULLTEXT CATALOG [FamilyTreeSearchCatalog];';
            END TRY
            BEGIN CATCH
                IF ERROR_MESSAGE() NOT LIKE N'%Full-Text Search is not installed%'
                    THROW;
            END CATCH
            """, suppressTransaction: true);
    }
}

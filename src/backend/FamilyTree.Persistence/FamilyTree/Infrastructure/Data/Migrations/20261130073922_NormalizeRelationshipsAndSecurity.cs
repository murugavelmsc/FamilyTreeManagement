using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyTree.Persistence.FamilyTree.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeRelationshipsAndSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SecurityStamp",
                table: "Users",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Category",
                table: "Relationships",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Subtype",
                table: "Relationships",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FamilyId",
                table: "Locations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE [Users]
                SET [SecurityStamp] = CONVERT(nvarchar(64), NEWID())
                WHERE [SecurityStamp] IS NULL OR [SecurityStamp] = '';

                UPDATE [Locations]
                SET [FamilyId] = [Persons].[FamilyId]
                FROM [Locations]
                INNER JOIN [Persons] ON [Persons].[Id] = [Locations].[PersonId]
                WHERE [Locations].[FamilyId] IS NULL;

                ;WITH [LocationFamilies] AS
                (
                    SELECT [LocationId], COUNT(DISTINCT [FamilyId]) AS [FamilyCount]
                    FROM [FamilyEvents]
                    WHERE [LocationId] IS NOT NULL
                    GROUP BY [LocationId]
                )
                UPDATE [Locations]
                SET [FamilyId] = [FamilyEvents].[FamilyId]
                FROM [Locations]
                INNER JOIN [LocationFamilies] ON [LocationFamilies].[LocationId] = [Locations].[Id]
                INNER JOIN [FamilyEvents] ON [FamilyEvents].[LocationId] = [Locations].[Id]
                WHERE [Locations].[FamilyId] IS NULL AND [LocationFamilies].[FamilyCount] = 1;

                IF EXISTS (SELECT 1 FROM [Locations] WHERE [FamilyId] IS NULL)
                    THROW 51000, 'Assign every existing location to a family before applying this migration.', 1;

                IF EXISTS
                (
                    SELECT 1 FROM [Locations]
                    INNER JOIN [FamilyEvents] ON [FamilyEvents].[LocationId] = [Locations].[Id]
                    WHERE [FamilyEvents].[FamilyId] <> [Locations].[FamilyId]
                )
                    THROW 51001, 'Resolve family ownership conflicts between locations and family events before applying this migration.', 1;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "SecurityStamp",
                table: "Users",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "FamilyId",
                table: "Locations",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.Sql(
                """
                UPDATE [Relationships]
                SET [Category] = 1, [Subtype] = 1, [RelationshipType] = 14
                WHERE [IsDeleted] = 0 AND [RelationshipType] IN (1, 2, 14);

                UPDATE [Relationships]
                SET [Category] = 1, [Subtype] = 2, [RelationshipType] = 14
                WHERE [IsDeleted] = 0 AND [RelationshipType] = 23;

                UPDATE [Relationships]
                SET [Category] = 1, [Subtype] = 3, [RelationshipType] = 14
                WHERE [IsDeleted] = 0 AND [RelationshipType] IN (20, 21);

                UPDATE [Relationships]
                SET [Category] = 1, [Subtype] = 4, [RelationshipType] = 14
                WHERE [IsDeleted] = 0 AND [RelationshipType] = 25;

                UPDATE [Relationships]
                SET [PersonId] = [RelatedPersonId], [RelatedPersonId] = [PersonId],
                    [Category] = 1, [Subtype] = 1, [RelationshipType] = 14
                WHERE [IsDeleted] = 0 AND [RelationshipType] IN (3, 4, 15, 31);

                UPDATE [Relationships]
                SET [PersonId] = [RelatedPersonId], [RelatedPersonId] = [PersonId],
                    [Category] = 1, [Subtype] = 2, [RelationshipType] = 14
                WHERE [IsDeleted] = 0 AND [RelationshipType] = 24;

                UPDATE [Relationships]
                SET [PersonId] = [RelatedPersonId], [RelatedPersonId] = [PersonId],
                    [Category] = 1, [Subtype] = 3, [RelationshipType] = 14
                WHERE [IsDeleted] = 0 AND [RelationshipType] = 22;

                UPDATE [Relationships]
                SET [PersonId] = [RelatedPersonId], [RelatedPersonId] = [PersonId],
                    [Category] = 1, [Subtype] = 4, [RelationshipType] = 14
                WHERE [IsDeleted] = 0 AND [RelationshipType] = 32;

                UPDATE [Relationships]
                SET [Category] = 2, [Subtype] = 7, [RelationshipType] = 41
                WHERE [IsDeleted] = 0 AND [RelationshipType] IN (5, 6, 41);

                UPDATE [Relationships]
                SET [Category] = 2, [Subtype] = 6, [RelationshipType] = 41
                WHERE [IsDeleted] = 0 AND [RelationshipType] IN (18, 19);

                UPDATE [Relationships]
                SET [PersonId] = [RelatedPersonId], [RelatedPersonId] = [PersonId]
                WHERE [IsDeleted] = 0 AND [Category] = 2 AND [PersonId] > [RelatedPersonId];

                ;WITH [DuplicateLinks] AS
                (
                    SELECT [Id], ROW_NUMBER() OVER
                    (
                        PARTITION BY [PersonId], [RelatedPersonId], [Category], [Subtype]
                        ORDER BY [CreatedDate], [Id]
                    ) AS [RowNumber]
                    FROM [Relationships]
                    WHERE [IsDeleted] = 0 AND [Category] IN (1, 2)
                )
                UPDATE [Relationships]
                SET [IsDeleted] = 1
                FROM [Relationships]
                INNER JOIN [DuplicateLinks] ON [DuplicateLinks].[Id] = [Relationships].[Id]
                WHERE [DuplicateLinks].[RowNumber] > 1;

                ;WITH [LegacySpouses] AS
                (
                    SELECT [r].[Id], [r].[PersonId], [r].[RelatedPersonId],
                        [p1].[FamilyId],
                        CASE WHEN [r].[PersonId] < [r].[RelatedPersonId] THEN [r].[PersonId] ELSE [r].[RelatedPersonId] END AS [Person1Id],
                        CASE WHEN [r].[PersonId] < [r].[RelatedPersonId] THEN [r].[RelatedPersonId] ELSE [r].[PersonId] END AS [Person2Id],
                        [r].[StartDate], [r].[EndDate], [r].[Notes], [r].[CreatedDate],
                        [r].[UpdatedDate], [r].[CreatedBy], [r].[ModifiedBy],
                        ROW_NUMBER() OVER
                        (
                            PARTITION BY [p1].[FamilyId],
                                CASE WHEN [r].[PersonId] < [r].[RelatedPersonId] THEN [r].[PersonId] ELSE [r].[RelatedPersonId] END,
                                CASE WHEN [r].[PersonId] < [r].[RelatedPersonId] THEN [r].[RelatedPersonId] ELSE [r].[PersonId] END
                            ORDER BY [r].[CreatedDate], [r].[Id]
                        ) AS [RowNumber]
                    FROM [Relationships] AS [r]
                    INNER JOIN [Persons] AS [p1] ON [p1].[Id] = [r].[PersonId]
                    INNER JOIN [Persons] AS [p2] ON [p2].[Id] = [r].[RelatedPersonId]
                    WHERE [r].[IsDeleted] = 0 AND [r].[RelationshipType] IN (7, 8, 16, 17)
                        AND [r].[PersonId] <> [r].[RelatedPersonId]
                        AND [p1].[FamilyId] = [p2].[FamilyId]
                )
                INSERT INTO [Marriages]
                (
                    [Id], [FamilyId], [Person1Id], [Person2Id], [MarriageDate],
                    [MarriagePlace], [MarriageType], [EndDate], [EndReason], [Notes],
                    [CreatedDate], [UpdatedDate], [CreatedBy], [ModifiedBy],
                    [IsDeleted], [DeletionBatchId]
                )
                SELECT NEWID(), [FamilyId], [Person1Id], [Person2Id], [StartDate],
                    NULL, 7, [EndDate], NULL, [Notes], [CreatedDate],
                    [UpdatedDate], [CreatedBy], [ModifiedBy], 0, NULL
                FROM [LegacySpouses] AS [spouse]
                WHERE [RowNumber] = 1
                    AND NOT EXISTS
                    (
                        SELECT 1 FROM [Marriages] AS [existing]
                        WHERE [existing].[IsDeleted] = 0
                            AND [existing].[FamilyId] = [spouse].[FamilyId]
                            AND
                            (
                                ([existing].[Person1Id] = [spouse].[Person1Id] AND [existing].[Person2Id] = [spouse].[Person2Id])
                                OR ([existing].[Person1Id] = [spouse].[Person2Id] AND [existing].[Person2Id] = [spouse].[Person1Id])
                            )
                    );

                UPDATE [Marriages]
                SET [MarriageType] = 7
                WHERE [MarriageType] IN (1, 2);

                UPDATE [Relationships]
                SET [IsDeleted] = 1
                WHERE [IsDeleted] = 0 AND [RelationshipType] IN (7, 8, 16, 17)
                    AND EXISTS
                    (
                        SELECT 1
                        FROM [Persons] AS [p1]
                        INNER JOIN [Persons] AS [p2] ON [p2].[Id] = [Relationships].[RelatedPersonId]
                        INNER JOIN [Marriages] AS [m]
                            ON [m].[FamilyId] = [p1].[FamilyId]
                            AND
                            (
                                ([m].[Person1Id] = [Relationships].[PersonId] AND [m].[Person2Id] = [Relationships].[RelatedPersonId])
                                OR ([m].[Person1Id] = [Relationships].[RelatedPersonId] AND [m].[Person2Id] = [Relationships].[PersonId])
                            )
                        WHERE [p1].[Id] = [Relationships].[PersonId]
                            AND [p1].[FamilyId] = [p2].[FamilyId]
                            AND [m].[IsDeleted] = 0
                    );
                """);

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReplacedByTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletionBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PersonFamilyMemberships_FamilyId_PersonId",
                table: "PersonFamilyMemberships",
                columns: new[] { "FamilyId", "PersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_Locations_FamilyId",
                table: "Locations",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId_SessionId",
                table: "RefreshTokens",
                columns: new[] { "UserId", "SessionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Locations_Families_FamilyId",
                table: "Locations",
                column: "FamilyId",
                principalTable: "Families",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.CreateIndex(
                name: "IX_Relationships_PersonId_RelatedPersonId_Category_Subtype",
                table: "Relationships",
                columns: new[] { "PersonId", "RelatedPersonId", "Category", "Subtype" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [Category] > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Locations_Families_FamilyId",
                table: "Locations");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropIndex(
                name: "IX_Relationships_PersonId_RelatedPersonId_Category_Subtype",
                table: "Relationships");

            migrationBuilder.DropIndex(
                name: "IX_PersonFamilyMemberships_FamilyId_PersonId",
                table: "PersonFamilyMemberships");

            migrationBuilder.DropIndex(
                name: "IX_Locations_FamilyId",
                table: "Locations");

            migrationBuilder.DropColumn(
                name: "SecurityStamp",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Relationships");

            migrationBuilder.DropColumn(
                name: "Subtype",
                table: "Relationships");

            migrationBuilder.DropColumn(
                name: "FamilyId",
                table: "Locations");
        }
    }
}

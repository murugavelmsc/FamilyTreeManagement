using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FamilyTree.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CompletePersonFamilyLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Documents_PersonId",
                table: "Documents");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "Roles",
                newName: "RoleId");

            migrationBuilder.RenameIndex(
                name: "IX_Relationships_RelatedPersonId",
                table: "Relationships",
                newName: "IX_PR_ToPersonId");

            migrationBuilder.RenameIndex(
                name: "IX_Relationships_PersonId",
                table: "Relationships",
                newName: "IX_PR_FromPersonId");

            migrationBuilder.AddColumn<Guid>(
                name: "DeletionBatchId",
                table: "Users",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletionBatchId",
                table: "UserRoles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletionBatchId",
                table: "Roles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletionBatchId",
                table: "Relationships",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Biography",
                table: "Persons",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BirthFamilyId",
                table: "Persons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DateOfBirthPrecision",
                table: "Persons",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DateOfDeathPrecision",
                table: "Persons",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletionBatchId",
                table: "Persons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Education",
                table: "Persons",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HideAddress",
                table: "Persons",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HideDateOfBirth",
                table: "Persons",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HideDocuments",
                table: "Persons",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HideEmail",
                table: "Persons",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HidePhone",
                table: "Persons",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HideProfile",
                table: "Persons",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeceased",
                table: "Persons",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "MiddleName",
                table: "Persons",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Persons",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Occupation",
                table: "Persons",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OriginalFamilyId",
                table: "Persons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfBirth",
                table: "Persons",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfDeath",
                table: "Persons",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Visibility",
                table: "Persons",
                type: "int",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AlterColumn<string>(
                name: "FamilyName",
                table: "Families",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "Families",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletionBatchId",
                table: "Families",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FamilyCode",
                table: "Families",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsPrivate",
                table: "Families",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Origin",
                table: "Families",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                table: "Families",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "Region",
                table: "Families",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AccessLevel",
                table: "Documents",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "Documents",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletionBatchId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Documents",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DocumentGroupId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<long>(
                name: "FileSizeBytes",
                table: "Documents",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "IsCurrent",
                table: "Documents",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "VersionNumber",
                table: "Documents",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletionBatchId",
                table: "Addresses",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Action = table.Column<int>(type: "int", nullable: false),
                    EntityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OldValues = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    NewValues = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ChangeDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "FamilySharings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SharedWithUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccessLevel = table.Column<int>(type: "int", nullable: false),
                    SharedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_FamilySharings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FamilySharings_Families_FamilyId",
                        column: x => x.FamilyId,
                        principalTable: "Families",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FamilySharings_Users_SharedWithUserId",
                        column: x => x.SharedWithUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Locations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LocationName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Street = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Village = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    State = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PostalCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Latitude = table.Column<double>(type: "float", nullable: true),
                    Longitude = table.Column<double>(type: "float", nullable: true),
                    ResidenceStartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResidenceEndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LocationType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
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
                    table.PrimaryKey("PK_Locations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Locations_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "Marriages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Person1Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Person2Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MarriageDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MarriagePlace = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MarriageType = table.Column<int>(type: "int", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndReason = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_Marriages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Marriages_Families_FamilyId",
                        column: x => x.FamilyId,
                        principalTable: "Families",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Marriages_Persons_Person1Id",
                        column: x => x.Person1Id,
                        principalTable: "Persons",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Marriages_Persons_Person2Id",
                        column: x => x.Person2Id,
                        principalTable: "Persons",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Media",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    MediaType = table.Column<int>(type: "int", nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ThumbnailPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UploadedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UploadedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ViewCount = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_Media", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Media_Families_FamilyId",
                        column: x => x.FamilyId,
                        principalTable: "Families",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Media_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NotificationType = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RelatedEntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RelatedEntityType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    NotificationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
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
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PersonFamilyMemberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MembershipType = table.Column<int>(type: "int", nullable: false, defaultValue: 2),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    PersonId1 = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_PersonFamilyMemberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonFamilyMemberships_Families_FamilyId",
                        column: x => x.FamilyId,
                        principalTable: "Families",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PersonFamilyMemberships_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_PersonFamilyMemberships_Persons_PersonId1",
                        column: x => x.PersonId1,
                        principalTable: "Persons",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PersonNames",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NameType = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    FirstName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MiddleName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LastName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    PersonId1 = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_PersonNames", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonNames_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PersonNames_Persons_PersonId1",
                        column: x => x.PersonId1,
                        principalTable: "Persons",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RelationshipTypes",
                columns: table => new
                {
                    RelationshipTypeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsDirectional = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RelationshipTypes", x => x.RelationshipTypeId);
                });

            migrationBuilder.CreateTable(
                name: "FamilyEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EventType = table.Column<int>(type: "int", nullable: false),
                    EventDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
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
                    table.PrimaryKey("PK_FamilyEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FamilyEvents_Families_FamilyId",
                        column: x => x.FamilyId,
                        principalTable: "Families",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FamilyEvents_Locations_LocationId",
                        column: x => x.LocationId,
                        principalTable: "Locations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_FamilyEvents_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id");
                });

            migrationBuilder.Sql(
                """
                UPDATE Persons
                SET DateOfBirthPrecision = CASE WHEN DateOfBirth IS NULL THEN 4 ELSE DateOfBirthPrecision END,
                    DateOfDeathPrecision = CASE WHEN DateOfDeath IS NULL THEN 4 ELSE DateOfDeathPrecision END,
                    IsDeceased = CASE WHEN DateOfDeath IS NOT NULL OR IsAlive = 0 THEN 1 ELSE 0 END;

                UPDATE Families
                SET FamilyCode = UPPER(CONCAT('FAM-', LEFT(REPLACE(CONVERT(NVARCHAR(36), Id), '-', ''), 12)))
                WHERE FamilyCode IS NULL OR LTRIM(RTRIM(FamilyCode)) = '';

                UPDATE Families
                SET FamilyCode = UPPER(FamilyCode);

                UPDATE family
                SET OwnerId = appUser.UserId
                FROM Families AS family
                INNER JOIN Users AS appUser
                    ON LOWER(LTRIM(RTRIM(family.CreatedBy))) = LOWER(LTRIM(RTRIM(appUser.Email)))
                WHERE family.OwnerId = '00000000-0000-0000-0000-000000000000'
                    AND appUser.IsDeleted = 0;

                IF EXISTS (SELECT 1 FROM Families WHERE OwnerId = '00000000-0000-0000-0000-000000000000')
                    THROW 51000, 'Assign an existing user as owner for every legacy family before applying this migration.', 1;

                DECLARE @OwnerDefaultConstraint sysname;
                SELECT @OwnerDefaultConstraint = constraintDefinition.name
                FROM sys.default_constraints AS constraintDefinition
                INNER JOIN sys.columns AS tableColumn
                    ON tableColumn.object_id = constraintDefinition.parent_object_id
                    AND tableColumn.column_id = constraintDefinition.parent_column_id
                WHERE constraintDefinition.parent_object_id = OBJECT_ID('Families')
                    AND tableColumn.name = 'OwnerId';

                IF @OwnerDefaultConstraint IS NOT NULL
                BEGIN
                    DECLARE @DropOwnerDefaultSql nvarchar(max);
                    SET @DropOwnerDefaultSql =
                        N'ALTER TABLE [dbo].[Families] DROP CONSTRAINT ' + QUOTENAME(@OwnerDefaultConstraint);
                    EXEC sys.sp_executesql @DropOwnerDefaultSql;
                END

                INSERT INTO FamilySharings
                    (Id, FamilyId, SharedWithUserId, AccessLevel, SharedDate, CreatedDate, IsDeleted)
                SELECT NEWID(), family.Id, family.OwnerId, 1, SYSUTCDATETIME(), SYSUTCDATETIME(), 0
                FROM Families AS family
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM FamilySharings AS sharing
                    WHERE sharing.FamilyId = family.Id
                        AND sharing.SharedWithUserId = family.OwnerId);

                INSERT INTO PersonFamilyMemberships
                    (Id, PersonId, FamilyId, MembershipType, IsPrimary, CreatedDate, IsDeleted)
                SELECT NEWID(), person.Id, person.FamilyId, 2, 1, SYSUTCDATETIME(), 0
                FROM Persons AS person
                WHERE person.IsDeleted = 0
                    AND NOT EXISTS (
                        SELECT 1
                        FROM PersonFamilyMemberships AS membership
                        WHERE membership.PersonId = person.Id
                            AND membership.IsPrimary = 1
                            AND membership.IsDeleted = 0);
                """);

            migrationBuilder.CreateIndex(
                name: "IX_PR_RelationshipTypeId",
                table: "Relationships",
                column: "RelationshipType");

            migrationBuilder.CreateIndex(
                name: "IX_Persons_DateOfBirth",
                table: "Persons",
                column: "DateOfBirth");

            migrationBuilder.CreateIndex(
                name: "IX_Persons_IsLiving",
                table: "Persons",
                column: "IsAlive");

            migrationBuilder.CreateIndex(
                name: "IX_Persons_LastName",
                table: "Persons",
                column: "LastName");

            migrationBuilder.CreateIndex(
                name: "IX_Families_FamilyCode",
                table: "Families",
                column: "FamilyCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Families_OwnerId",
                table: "Families",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_DocumentGroupId_VersionNumber",
                table: "Documents",
                columns: new[] { "DocumentGroupId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Documents_PersonId_IsCurrent",
                table: "Documents",
                columns: new[] { "PersonId", "IsCurrent" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId_EntityName_ChangeDate",
                table: "AuditLogs",
                columns: new[] { "UserId", "EntityName", "ChangeDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FamilyEvents_FamilyId_EventDate",
                table: "FamilyEvents",
                columns: new[] { "FamilyId", "EventDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FamilyEvents_LocationId",
                table: "FamilyEvents",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_FamilyEvents_PersonId_EventType",
                table: "FamilyEvents",
                columns: new[] { "PersonId", "EventType" });

            migrationBuilder.CreateIndex(
                name: "IX_FE_EventDate",
                table: "FamilyEvents",
                column: "EventDate");

            migrationBuilder.CreateIndex(
                name: "IX_FE_FamilyId",
                table: "FamilyEvents",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_FE_PersonId",
                table: "FamilyEvents",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_FamilySharings_FamilyId_SharedWithUserId",
                table: "FamilySharings",
                columns: new[] { "FamilyId", "SharedWithUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FU_FamilyId",
                table: "FamilySharings",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_FU_UserId",
                table: "FamilySharings",
                column: "SharedWithUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Locations_PersonId",
                table: "Locations",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Marriages_FamilyId",
                table: "Marriages",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Marriages_Person1Id_Person2Id",
                table: "Marriages",
                columns: new[] { "Person1Id", "Person2Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Marriages_Person2Id",
                table: "Marriages",
                column: "Person2Id");

            migrationBuilder.CreateIndex(
                name: "IX_Media_FamilyId_PersonId",
                table: "Media",
                columns: new[] { "FamilyId", "PersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_Media_PersonId",
                table: "Media",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_IsRead",
                table: "Notifications",
                columns: new[] { "UserId", "IsRead" });

            migrationBuilder.CreateIndex(
                name: "IX_PersonFamilyMemberships_FamilyId",
                table: "PersonFamilyMemberships",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonFamilyMemberships_PersonId",
                table: "PersonFamilyMemberships",
                column: "PersonId",
                unique: true,
                filter: "[IsPrimary] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_PersonFamilyMemberships_PersonId_FamilyId_MembershipType",
                table: "PersonFamilyMemberships",
                columns: new[] { "PersonId", "FamilyId", "MembershipType" });

            migrationBuilder.CreateIndex(
                name: "IX_PersonFamilyMemberships_PersonId1",
                table: "PersonFamilyMemberships",
                column: "PersonId1");

            migrationBuilder.CreateIndex(
                name: "IX_PersonNames_IsCurrent",
                table: "PersonNames",
                column: "IsCurrent");

            migrationBuilder.CreateIndex(
                name: "IX_PersonNames_PersonId",
                table: "PersonNames",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonNames_PersonId_NameType_IsCurrent",
                table: "PersonNames",
                columns: new[] { "PersonId", "NameType", "IsCurrent" });

            migrationBuilder.CreateIndex(
                name: "IX_PersonNames_PersonId1",
                table: "PersonNames",
                column: "PersonId1");

            migrationBuilder.CreateIndex(
                name: "IX_RelationshipTypes_Name",
                table: "RelationshipTypes",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "FamilyEvents");

            migrationBuilder.DropTable(
                name: "FamilySharings");

            migrationBuilder.DropTable(
                name: "Marriages");

            migrationBuilder.DropTable(
                name: "Media");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "PersonFamilyMemberships");

            migrationBuilder.DropTable(
                name: "PersonNames");

            migrationBuilder.DropTable(
                name: "RelationshipTypes");

            migrationBuilder.DropTable(
                name: "Locations");

            migrationBuilder.DropIndex(
                name: "IX_PR_RelationshipTypeId",
                table: "Relationships");

            migrationBuilder.DropIndex(
                name: "IX_Persons_DateOfBirth",
                table: "Persons");

            migrationBuilder.DropIndex(
                name: "IX_Persons_IsLiving",
                table: "Persons");

            migrationBuilder.DropIndex(
                name: "IX_Persons_LastName",
                table: "Persons");

            migrationBuilder.DropIndex(
                name: "IX_Families_FamilyCode",
                table: "Families");

            migrationBuilder.DropIndex(
                name: "IX_Families_OwnerId",
                table: "Families");

            migrationBuilder.DropIndex(
                name: "IX_Documents_DocumentGroupId_VersionNumber",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_PersonId_IsCurrent",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "DeletionBatchId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "DeletionBatchId",
                table: "UserRoles");

            migrationBuilder.DropColumn(
                name: "DeletionBatchId",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "DeletionBatchId",
                table: "Relationships");

            migrationBuilder.DropColumn(
                name: "Biography",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "BirthFamilyId",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "DateOfBirthPrecision",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "DateOfDeathPrecision",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "DeletionBatchId",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "Education",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "HideAddress",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "HideDateOfBirth",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "HideDocuments",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "HideEmail",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "HidePhone",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "HideProfile",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "IsDeceased",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "MiddleName",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "Occupation",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "OriginalFamilyId",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "PlaceOfBirth",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "PlaceOfDeath",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "Visibility",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "DeletionBatchId",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "FamilyCode",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "IsPrivate",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "Origin",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "Region",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "AccessLevel",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "DeletionBatchId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "DocumentGroupId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "FileSizeBytes",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "IsCurrent",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "VersionNumber",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "DeletionBatchId",
                table: "Addresses");

            migrationBuilder.RenameColumn(
                name: "RoleId",
                table: "Roles",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_PR_ToPersonId",
                table: "Relationships",
                newName: "IX_Relationships_RelatedPersonId");

            migrationBuilder.RenameIndex(
                name: "IX_PR_FromPersonId",
                table: "Relationships",
                newName: "IX_Relationships_PersonId");

            migrationBuilder.AlterColumn<string>(
                name: "FamilyName",
                table: "Families",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.CreateIndex(
                name: "IX_Documents_PersonId",
                table: "Documents",
                column: "PersonId");
        }
    }
}

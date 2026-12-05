using FamilyTree.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyTree.Persistence.FamilyTree.Infrastructure.Data.Migrations;

[DbContext(typeof(FamilyTreeDbContext))]
[Migration("20261205000200_AddEmailVerificationAndPasswordReset")]
public sealed class AddEmailVerificationAndPasswordReset : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>("EmailConfirmed", "Users", type: "bit", nullable: true, defaultValue: true);
        migrationBuilder.AlterColumn<bool>(
            name: "EmailConfirmed",
            table: "Users",
            type: "bit",
            nullable: false,
            defaultValue: false,
            oldClrType: typeof(bool),
            oldType: "bit",
            oldNullable: true,
            oldDefaultValue: true);
        migrationBuilder.AddColumn<string>("EmailVerificationTokenHash", "Users", type: "nvarchar(64)", maxLength: 64, nullable: true);
        migrationBuilder.AddColumn<DateTime>("EmailVerificationTokenExpiresAt", "Users", type: "datetime2", nullable: true);
        migrationBuilder.AddColumn<string>("PasswordResetTokenHash", "Users", type: "nvarchar(64)", maxLength: 64, nullable: true);
        migrationBuilder.AddColumn<DateTime>("PasswordResetTokenExpiresAt", "Users", type: "datetime2", nullable: true);
        migrationBuilder.CreateIndex("IX_Users_EmailVerificationTokenHash", "Users", "EmailVerificationTokenHash", unique: true, filter: "[EmailVerificationTokenHash] IS NOT NULL");
        migrationBuilder.CreateIndex("IX_Users_PasswordResetTokenHash", "Users", "PasswordResetTokenHash", unique: true, filter: "[PasswordResetTokenHash] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_Users_EmailVerificationTokenHash", "Users");
        migrationBuilder.DropIndex("IX_Users_PasswordResetTokenHash", "Users");
        migrationBuilder.DropColumn("EmailConfirmed", "Users");
        migrationBuilder.DropColumn("EmailVerificationTokenHash", "Users");
        migrationBuilder.DropColumn("EmailVerificationTokenExpiresAt", "Users");
        migrationBuilder.DropColumn("PasswordResetTokenHash", "Users");
        migrationBuilder.DropColumn("PasswordResetTokenExpiresAt", "Users");
    }
}

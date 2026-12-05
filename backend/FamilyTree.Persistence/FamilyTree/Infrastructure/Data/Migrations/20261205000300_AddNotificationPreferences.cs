using FamilyTree.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyTree.Persistence.FamilyTree.Infrastructure.Data.Migrations;

[DbContext(typeof(FamilyTreeDbContext))]
[Migration("20261205000300_AddNotificationPreferences")]
public sealed class AddNotificationPreferences : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>("EmailNotificationsEnabled", "Users", type: "bit", nullable: false, defaultValue: true);
        migrationBuilder.AddColumn<bool>("PushNotificationsEnabled", "Users", type: "bit", nullable: false, defaultValue: true);
        migrationBuilder.AddColumn<bool>("BirthdayRemindersEnabled", "Users", type: "bit", nullable: false, defaultValue: true);
        migrationBuilder.AddColumn<bool>("AnniversaryRemindersEnabled", "Users", type: "bit", nullable: false, defaultValue: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("EmailNotificationsEnabled", "Users");
        migrationBuilder.DropColumn("PushNotificationsEnabled", "Users");
        migrationBuilder.DropColumn("BirthdayRemindersEnabled", "Users");
        migrationBuilder.DropColumn("AnniversaryRemindersEnabled", "Users");
    }
}

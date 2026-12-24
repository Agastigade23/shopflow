using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Identity.Infrastructure.Persistence.Migrations;

[DbContext(typeof(IdentityDbContext))]
[Migration("20261222090000_AddUsername")]
public sealed class AddUsername : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "Username", table: "users", type: "character varying(254)", nullable: true);
        migrationBuilder.AddColumn<string>(name: "NormalizedUsername", table: "users", type: "character varying(254)", nullable: true);
        migrationBuilder.Sql("UPDATE users SET \"Username\" = 'user_' || replace(\"Id\"::text, '-', ''), \"NormalizedUsername\" = upper('user_' || replace(\"Id\"::text, '-', ''))");
        migrationBuilder.AlterColumn<string>(name: "Username", table: "users", type: "character varying(254)", nullable: false, oldClrType: typeof(string), oldNullable: true);
        migrationBuilder.AlterColumn<string>(name: "NormalizedUsername", table: "users", type: "character varying(254)", nullable: false, oldClrType: typeof(string), oldNullable: true);
        migrationBuilder.CreateIndex(name: "ux_users_normalized_username", table: "users", column: "NormalizedUsername", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "ux_users_normalized_username", table: "users");
        migrationBuilder.DropColumn(name: "NormalizedUsername", table: "users");
        migrationBuilder.DropColumn(name: "Username", table: "users");
    }
}

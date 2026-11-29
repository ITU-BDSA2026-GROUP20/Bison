using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bison.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEquippedReskin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EquippedReskinId",
                table: "users",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_EquippedReskinId",
                table: "users",
                column: "EquippedReskinId");

            migrationBuilder.AddForeignKey(
                name: "FK_users_battlePass_EquippedReskinId",
                table: "users",
                column: "EquippedReskinId",
                principalTable: "battlePass",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_users_battlePass_EquippedReskinId",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_users_EquippedReskinId",
                table: "users");

            migrationBuilder.DropColumn(
                name: "EquippedReskinId",
                table: "users");
        }
    }
}

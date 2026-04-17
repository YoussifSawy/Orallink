using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oralink.Migrations
{
    /// <inheritdoc />
    public partial class AddIsAllowedToDeadlineSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsAllowed",
                table: "DeadlineSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "DeadlineSettings",
                keyColumn: "Id",
                keyValue: 1,
                column: "IsAllowed",
                value: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsAllowed",
                table: "DeadlineSettings");
        }
    }
}

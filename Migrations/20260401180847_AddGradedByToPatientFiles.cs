using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oralink.Migrations
{
    /// <inheritdoc />
    public partial class AddGradedByToPatientFiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GradedBy",
                table: "PatientFiles",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GradedBy",
                table: "PatientFiles");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oralink.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientImagesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PostPatientImage",
                table: "PatientFiles");

            migrationBuilder.DropColumn(
                name: "PrePatientImage",
                table: "PatientFiles");

            migrationBuilder.CreateTable(
                name: "PatientImages",
                columns: table => new
                {
                    ImageId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FileId = table.Column<long>(type: "bigint", nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ImageType = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientImages", x => x.ImageId);
                    table.ForeignKey(
                        name: "FK_PatientImages_PatientFiles_FileId",
                        column: x => x.FileId,
                        principalTable: "PatientFiles",
                        principalColumn: "FileId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PatientImages_FileId",
                table: "PatientImages",
                column: "FileId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PatientImages");

            migrationBuilder.AddColumn<string>(
                name: "PostPatientImage",
                table: "PatientFiles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrePatientImage",
                table: "PatientFiles",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}

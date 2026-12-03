using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class ConvertTournamentSportToSportId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Sport",
                table: "SportSphere_Tournaments");

            migrationBuilder.AddColumn<int>(
                name: "SportId",
                table: "SportSphere_Tournaments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_Tournaments_SportId",
                table: "SportSphere_Tournaments",
                column: "SportId");

            migrationBuilder.AddForeignKey(
                name: "FK_SportSphere_Tournaments_SportSphere_Sports_SportId",
                table: "SportSphere_Tournaments",
                column: "SportId",
                principalTable: "SportSphere_Sports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SportSphere_Tournaments_SportSphere_Sports_SportId",
                table: "SportSphere_Tournaments");

            migrationBuilder.DropIndex(
                name: "IX_SportSphere_Tournaments_SportId",
                table: "SportSphere_Tournaments");

            migrationBuilder.DropColumn(
                name: "SportId",
                table: "SportSphere_Tournaments");

            migrationBuilder.AddColumn<string>(
                name: "Sport",
                table: "SportSphere_Tournaments",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}

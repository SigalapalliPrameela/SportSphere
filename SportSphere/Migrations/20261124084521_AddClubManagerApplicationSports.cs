using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddClubManagerApplicationSports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SportSphere_ClubManagerApplicationSports",
                columns: table => new
                {
                    ClubManagerApplicationId = table.Column<int>(type: "int", nullable: false),
                    SportId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_ClubManagerApplicationSports", x => new { x.ClubManagerApplicationId, x.SportId });
                    table.ForeignKey(
                        name: "FK_SportSphere_ClubManagerApplicationSports_SportSphere_ClubManagerApplications_ClubManagerApplicationId",
                        column: x => x.ClubManagerApplicationId,
                        principalTable: "SportSphere_ClubManagerApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_ClubManagerApplicationSports_SportSphere_Sports_SportId",
                        column: x => x.SportId,
                        principalTable: "SportSphere_Sports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_ClubManagerApplicationSports_SportId",
                table: "SportSphere_ClubManagerApplicationSports",
                column: "SportId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SportSphere_ClubManagerApplicationSports");
        }
    }
}

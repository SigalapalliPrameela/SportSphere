using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddClubSportRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SportSphere_ClubSports",
                columns: table => new
                {
                    ClubId = table.Column<int>(type: "int", nullable: false),
                    SportId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_ClubSports", x => new { x.ClubId, x.SportId });
                    table.ForeignKey(
                        name: "FK_SportSphere_ClubSports_SportSphere_Clubs_ClubId",
                        column: x => x.ClubId,
                        principalTable: "SportSphere_Clubs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SportSphere_ClubSports_SportSphere_Sports_SportId",
                        column: x => x.SportId,
                        principalTable: "SportSphere_Sports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_ClubSports_SportId",
                table: "SportSphere_ClubSports",
                column: "SportId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SportSphere_ClubSports");
        }
    }
}

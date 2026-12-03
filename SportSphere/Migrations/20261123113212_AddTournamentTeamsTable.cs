using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentTeamsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SportSphere_TournamentTeams",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TournamentId = table.Column<int>(type: "int", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    RegisteredOn = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_TournamentTeams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportSphere_TournamentTeams_SportSphere_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "SportSphere_Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_TournamentTeams_SportSphere_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalTable: "SportSphere_Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TournamentTeams_TeamId",
                table: "SportSphere_TournamentTeams",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TournamentTeams_TournamentId_TeamId",
                table: "SportSphere_TournamentTeams",
                columns: new[] { "TournamentId", "TeamId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SportSphere_TournamentTeams");
        }
    }
}

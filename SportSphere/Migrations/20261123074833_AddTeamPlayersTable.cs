using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddTeamPlayersTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SportsSphere_Teams_SportSphere_ClubSports_ClubId_SportId",
                table: "SportsSphere_Teams");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SportsSphere_Teams",
                table: "SportsSphere_Teams");

            migrationBuilder.RenameTable(
                name: "SportsSphere_Teams",
                newName: "SportSphere_Teams");

            migrationBuilder.RenameIndex(
                name: "IX_SportsSphere_Teams_ClubId_SportId",
                table: "SportSphere_Teams",
                newName: "IX_SportSphere_Teams_ClubId_SportId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SportSphere_Teams",
                table: "SportSphere_Teams",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "SportSphere_TeamPlayers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    JoinedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LeftOn = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_TeamPlayers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportSphere_TeamPlayers_SportSphere_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "SportSphere_Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_TeamPlayers_SportSphere_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "SportSphere_Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TeamPlayers_PlayerId",
                table: "SportSphere_TeamPlayers",
                column: "PlayerId",
                unique: true,
                filter: "[LeftOn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TeamPlayers_TeamId",
                table: "SportSphere_TeamPlayers",
                column: "TeamId");

            migrationBuilder.AddForeignKey(
                name: "FK_SportSphere_Teams_SportSphere_ClubSports_ClubId_SportId",
                table: "SportSphere_Teams",
                columns: new[] { "ClubId", "SportId" },
                principalTable: "SportSphere_ClubSports",
                principalColumns: new[] { "ClubId", "SportId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SportSphere_Teams_SportSphere_ClubSports_ClubId_SportId",
                table: "SportSphere_Teams");

            migrationBuilder.DropTable(
                name: "SportSphere_TeamPlayers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SportSphere_Teams",
                table: "SportSphere_Teams");

            migrationBuilder.RenameTable(
                name: "SportSphere_Teams",
                newName: "SportsSphere_Teams");

            migrationBuilder.RenameIndex(
                name: "IX_SportSphere_Teams_ClubId_SportId",
                table: "SportsSphere_Teams",
                newName: "IX_SportsSphere_Teams_ClubId_SportId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SportsSphere_Teams",
                table: "SportsSphere_Teams",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SportsSphere_Teams_SportSphere_ClubSports_ClubId_SportId",
                table: "SportsSphere_Teams",
                columns: new[] { "ClubId", "SportId" },
                principalTable: "SportSphere_ClubSports",
                principalColumns: new[] { "ClubId", "SportId" },
                onDelete: ReferentialAction.Restrict);
        }
    }
}

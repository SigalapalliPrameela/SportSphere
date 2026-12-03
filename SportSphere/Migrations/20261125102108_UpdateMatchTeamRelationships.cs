using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class UpdateMatchTeamRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SportSphere_Matches_SportSphere_Tournaments_TournamentId",
                table: "SportSphere_Matches");

            migrationBuilder.DropColumn(
                name: "TeamA",
                table: "SportSphere_Matches");

            migrationBuilder.DropColumn(
                name: "TeamB",
                table: "SportSphere_Matches");

            migrationBuilder.AddColumn<int>(
                name: "TeamAId",
                table: "SportSphere_Matches",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TeamBId",
                table: "SportSphere_Matches",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "SportSphere_TournamentTeamApplications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TournamentId = table.Column<int>(type: "int", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    AppliedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    AppliedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    ReviewedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_TournamentTeamApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportSphere_TournamentTeamApplications_SportSphere_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "SportSphere_Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_TournamentTeamApplications_SportSphere_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalTable: "SportSphere_Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_TournamentTeamApplications_SportSphere_Users_AppliedByUserId",
                        column: x => x.AppliedByUserId,
                        principalTable: "SportSphere_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_TournamentTeamApplications_SportSphere_Users_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "SportSphere_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_Matches_TeamAId",
                table: "SportSphere_Matches",
                column: "TeamAId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_Matches_TeamBId",
                table: "SportSphere_Matches",
                column: "TeamBId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SportSphere_Matches_DifferentTeams",
                table: "SportSphere_Matches",
                sql: "[TeamAId] <> [TeamBId]");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TournamentTeamApplications_AppliedByUserId",
                table: "SportSphere_TournamentTeamApplications",
                column: "AppliedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TournamentTeamApplications_ReviewedByUserId",
                table: "SportSphere_TournamentTeamApplications",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TournamentTeamApplications_TeamId",
                table: "SportSphere_TournamentTeamApplications",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TournamentTeamApplications_TournamentId_TeamId",
                table: "SportSphere_TournamentTeamApplications",
                columns: new[] { "TournamentId", "TeamId" },
                unique: true,
                filter: "[Status] = 'Pending'");

            migrationBuilder.AddForeignKey(
                name: "FK_SportSphere_Matches_SportSphere_Teams_TeamAId",
                table: "SportSphere_Matches",
                column: "TeamAId",
                principalTable: "SportSphere_Teams",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SportSphere_Matches_SportSphere_Teams_TeamBId",
                table: "SportSphere_Matches",
                column: "TeamBId",
                principalTable: "SportSphere_Teams",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SportSphere_Matches_SportSphere_Tournaments_TournamentId",
                table: "SportSphere_Matches",
                column: "TournamentId",
                principalTable: "SportSphere_Tournaments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SportSphere_Matches_SportSphere_Teams_TeamAId",
                table: "SportSphere_Matches");

            migrationBuilder.DropForeignKey(
                name: "FK_SportSphere_Matches_SportSphere_Teams_TeamBId",
                table: "SportSphere_Matches");

            migrationBuilder.DropForeignKey(
                name: "FK_SportSphere_Matches_SportSphere_Tournaments_TournamentId",
                table: "SportSphere_Matches");

            migrationBuilder.DropTable(
                name: "SportSphere_TournamentTeamApplications");

            migrationBuilder.DropIndex(
                name: "IX_SportSphere_Matches_TeamAId",
                table: "SportSphere_Matches");

            migrationBuilder.DropIndex(
                name: "IX_SportSphere_Matches_TeamBId",
                table: "SportSphere_Matches");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SportSphere_Matches_DifferentTeams",
                table: "SportSphere_Matches");

            migrationBuilder.DropColumn(
                name: "TeamAId",
                table: "SportSphere_Matches");

            migrationBuilder.DropColumn(
                name: "TeamBId",
                table: "SportSphere_Matches");

            migrationBuilder.AddColumn<string>(
                name: "TeamA",
                table: "SportSphere_Matches",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TeamB",
                table: "SportSphere_Matches",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddForeignKey(
                name: "FK_SportSphere_Matches_SportSphere_Tournaments_TournamentId",
                table: "SportSphere_Matches",
                column: "TournamentId",
                principalTable: "SportSphere_Tournaments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchScore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SportSphere_MatchScores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MatchId = table.Column<int>(type: "int", nullable: false),
                    ResultType = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    WinnerTeamId = table.Column<int>(type: "int", nullable: true),
                    ResultSummary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FinalizedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinalizedByOfficialUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    LastUpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_MatchScores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportSphere_MatchScores_SportSphere_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "SportSphere_Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_MatchScores_MatchId",
                table: "SportSphere_MatchScores",
                column: "MatchId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SportSphere_MatchScores");
        }
    }
}

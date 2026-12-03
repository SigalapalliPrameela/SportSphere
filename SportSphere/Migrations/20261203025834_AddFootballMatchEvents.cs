using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddFootballMatchEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SportSphere_MatchEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MatchId = table.Column<int>(type: "int", nullable: false),
                    EventType = table.Column<int>(type: "int", nullable: false),
                    RecordedByOfficialUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CorrectsEventId = table.Column<int>(type: "int", nullable: true),
                    CorrectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsVoided = table.Column<bool>(type: "bit", nullable: false),
                    VoidedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedByOfficialUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_MatchEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportSphere_MatchEvents_SportSphere_MatchEvents_CorrectsEventId",
                        column: x => x.CorrectsEventId,
                        principalTable: "SportSphere_MatchEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_MatchEvents_SportSphere_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "SportSphere_Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SportSphere_MatchPlayerParticipations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MatchId = table.Column<int>(type: "int", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    IsStartingPlayer = table.Column<bool>(type: "bit", nullable: false),
                    StartedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_MatchPlayerParticipations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportSphere_MatchPlayerParticipations_SportSphere_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "SportSphere_Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_MatchPlayerParticipations_SportSphere_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "SportSphere_Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_MatchPlayerParticipations_SportSphere_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "SportSphere_Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SportSphere_FootballEventDetails",
                columns: table => new
                {
                    MatchEventId = table.Column<int>(type: "int", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    PlayerId = table.Column<int>(type: "int", nullable: true),
                    BeneficiaryTeamId = table.Column<int>(type: "int", nullable: true),
                    OutgoingPlayerId = table.Column<int>(type: "int", nullable: true),
                    IncomingPlayerId = table.Column<int>(type: "int", nullable: true),
                    AssistPlayerId = table.Column<int>(type: "int", nullable: true),
                    Period = table.Column<int>(type: "int", nullable: false),
                    PeriodMinute = table.Column<int>(type: "int", nullable: false),
                    AddedTimeMinute = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_FootballEventDetails", x => x.MatchEventId);
                    table.ForeignKey(
                        name: "FK_SportSphere_FootballEventDetails_SportSphere_MatchEvents_MatchEventId",
                        column: x => x.MatchEventId,
                        principalTable: "SportSphere_MatchEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_FootballEventDetails_SportSphere_Players_AssistPlayerId",
                        column: x => x.AssistPlayerId,
                        principalTable: "SportSphere_Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_FootballEventDetails_SportSphere_Players_IncomingPlayerId",
                        column: x => x.IncomingPlayerId,
                        principalTable: "SportSphere_Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_FootballEventDetails_SportSphere_Players_OutgoingPlayerId",
                        column: x => x.OutgoingPlayerId,
                        principalTable: "SportSphere_Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_FootballEventDetails_SportSphere_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "SportSphere_Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_FootballEventDetails_SportSphere_Teams_BeneficiaryTeamId",
                        column: x => x.BeneficiaryTeamId,
                        principalTable: "SportSphere_Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_FootballEventDetails_SportSphere_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "SportSphere_Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_FootballEventDetails_AssistPlayerId",
                table: "SportSphere_FootballEventDetails",
                column: "AssistPlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_FootballEventDetails_BeneficiaryTeamId",
                table: "SportSphere_FootballEventDetails",
                column: "BeneficiaryTeamId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_FootballEventDetails_IncomingPlayerId",
                table: "SportSphere_FootballEventDetails",
                column: "IncomingPlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_FootballEventDetails_OutgoingPlayerId",
                table: "SportSphere_FootballEventDetails",
                column: "OutgoingPlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_FootballEventDetails_PlayerId",
                table: "SportSphere_FootballEventDetails",
                column: "PlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_FootballEventDetails_TeamId",
                table: "SportSphere_FootballEventDetails",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_MatchEvents_CorrectsEventId",
                table: "SportSphere_MatchEvents",
                column: "CorrectsEventId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_MatchEvents_MatchId",
                table: "SportSphere_MatchEvents",
                column: "MatchId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_MatchPlayerParticipations_MatchId_PlayerId",
                table: "SportSphere_MatchPlayerParticipations",
                columns: new[] { "MatchId", "PlayerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_MatchPlayerParticipations_PlayerId",
                table: "SportSphere_MatchPlayerParticipations",
                column: "PlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_MatchPlayerParticipations_TeamId",
                table: "SportSphere_MatchPlayerParticipations",
                column: "TeamId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SportSphere_FootballEventDetails");

            migrationBuilder.DropTable(
                name: "SportSphere_MatchPlayerParticipations");

            migrationBuilder.DropTable(
                name: "SportSphere_MatchEvents");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddClubIdToTournamentRegistrations : Migration
    {
        /// <inheritdoc />

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Add ClubId as nullable temporarily.
            migrationBuilder.AddColumn<int>(
                name: "ClubId",
                table: "SportSphere_TournamentTeams",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ClubId",
                table: "SportSphere_TournamentTeamApplications",
                type: "int",
                nullable: true);

            // 2. Backfill ClubId using the existing TeamId.
            migrationBuilder.Sql(@"
        UPDATE tt
        SET tt.ClubId = t.ClubId
        FROM SportSphere_TournamentTeams tt
        INNER JOIN SportSphere_Teams t
            ON tt.TeamId = t.Id;
    ");

            migrationBuilder.Sql(@"
        UPDATE a
        SET a.ClubId = t.ClubId
        FROM SportSphere_TournamentTeamApplications a
        INNER JOIN SportSphere_Teams t
            ON a.TeamId = t.Id;
    ");

            // 3. Make ClubId non-nullable after backfilling.
            migrationBuilder.AlterColumn<int>(
                name: "ClubId",
                table: "SportSphere_TournamentTeams",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ClubId",
                table: "SportSphere_TournamentTeamApplications",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 4. Create indexes.
            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TournamentTeams_ClubId",
                table: "SportSphere_TournamentTeams",
                column: "ClubId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TournamentTeams_TournamentId_ClubId",
                table: "SportSphere_TournamentTeams",
                columns: new[] { "TournamentId", "ClubId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TournamentTeamApplications_ClubId",
                table: "SportSphere_TournamentTeamApplications",
                column: "ClubId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_TournamentTeamApplications_TournamentId_ClubId",
                table: "SportSphere_TournamentTeamApplications",
                columns: new[] { "TournamentId", "ClubId" },
                unique: true,
                filter: "[Status] = 'Pending'");

            // 5. Add foreign keys.
            migrationBuilder.AddForeignKey(
                name: "FK_SportSphere_TournamentTeamApplications_SportSphere_Clubs_ClubId",
                table: "SportSphere_TournamentTeamApplications",
                column: "ClubId",
                principalTable: "SportSphere_Clubs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SportSphere_TournamentTeams_SportSphere_Clubs_ClubId",
                table: "SportSphere_TournamentTeams",
                column: "ClubId",
                principalTable: "SportSphere_Clubs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SportSphere_TournamentTeamApplications_SportSphere_Clubs_ClubId",
                table: "SportSphere_TournamentTeamApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_SportSphere_TournamentTeams_SportSphere_Clubs_ClubId",
                table: "SportSphere_TournamentTeams");

            migrationBuilder.DropIndex(
                name: "IX_SportSphere_TournamentTeams_ClubId",
                table: "SportSphere_TournamentTeams");

            migrationBuilder.DropIndex(
                name: "IX_SportSphere_TournamentTeams_TournamentId_ClubId",
                table: "SportSphere_TournamentTeams");

            migrationBuilder.DropIndex(
                name: "IX_SportSphere_TournamentTeamApplications_ClubId",
                table: "SportSphere_TournamentTeamApplications");

            migrationBuilder.DropIndex(
                name: "IX_SportSphere_TournamentTeamApplications_TournamentId_ClubId",
                table: "SportSphere_TournamentTeamApplications");

            migrationBuilder.DropColumn(
                name: "ClubId",
                table: "SportSphere_TournamentTeams");

            migrationBuilder.DropColumn(
                name: "ClubId",
                table: "SportSphere_TournamentTeamApplications");
        }
    }
}

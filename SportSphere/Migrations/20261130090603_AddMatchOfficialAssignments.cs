using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchOfficialAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SportSphere_MatchOfficialAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MatchId = table.Column<int>(type: "int", nullable: false),
                    OfficialUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AssignedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AssignedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeactivatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_MatchOfficialAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportSphere_MatchOfficialAssignments_SportSphere_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "SportSphere_Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_MatchOfficialAssignments_SportSphere_Users_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "SportSphere_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_MatchOfficialAssignments_SportSphere_Users_OfficialUserId",
                        column: x => x.OfficialUserId,
                        principalTable: "SportSphere_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_MatchOfficialAssignments_AssignedByUserId",
                table: "SportSphere_MatchOfficialAssignments",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_MatchOfficialAssignments_MatchId",
                table: "SportSphere_MatchOfficialAssignments",
                column: "MatchId",
                unique: true,
                filter: "[DeactivatedOnUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_MatchOfficialAssignments_OfficialUserId",
                table: "SportSphere_MatchOfficialAssignments",
                column: "OfficialUserId",
                filter: "[DeactivatedOnUtc] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SportSphere_MatchOfficialAssignments");
        }
    }
}

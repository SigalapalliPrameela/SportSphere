using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddClubManagerWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SportSphere_ClubManagerApplications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ApplicationType = table.Column<int>(type: "int", nullable: false),
                    ClubId = table.Column<int>(type: "int", nullable: true),
                    ProposedClubName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ProposedCity = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ProposedFoundedYear = table.Column<int>(type: "int", nullable: true),
                    CurrentPositionInClub = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReasonForRequest = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AppliedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    ReviewedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_ClubManagerApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportSphere_ClubManagerApplications_SportSphere_Clubs_ClubId",
                        column: x => x.ClubId,
                        principalTable: "SportSphere_Clubs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_ClubManagerApplications_SportSphere_Users_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "SportSphere_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_ClubManagerApplications_SportSphere_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "SportSphere_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SportSphere_ClubManagers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClubId = table.Column<int>(type: "int", nullable: false),
                    AssignedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeactivatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_ClubManagers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportSphere_ClubManagers_SportSphere_Clubs_ClubId",
                        column: x => x.ClubId,
                        principalTable: "SportSphere_Clubs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_ClubManagers_SportSphere_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "SportSphere_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_ClubManagerApplications_ClubId",
                table: "SportSphere_ClubManagerApplications",
                column: "ClubId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_ClubManagerApplications_ReviewedByUserId",
                table: "SportSphere_ClubManagerApplications",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_ClubManagerApplications_UserId",
                table: "SportSphere_ClubManagerApplications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_ClubManagers_ClubId",
                table: "SportSphere_ClubManagers",
                column: "ClubId",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_ClubManagers_UserId",
                table: "SportSphere_ClubManagers",
                column: "UserId",
                unique: true,
                filter: "[IsActive] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SportSphere_ClubManagerApplications");

            migrationBuilder.DropTable(
                name: "SportSphere_ClubManagers");
        }
    }
}

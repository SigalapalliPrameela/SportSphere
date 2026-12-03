using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SportSphere_Notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecipientUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    ReadOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RelatedApplicationId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportSphere_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportSphere_Notifications_SportSphere_TournamentTeamApplications_RelatedApplicationId",
                        column: x => x.RelatedApplicationId,
                        principalTable: "SportSphere_TournamentTeamApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SportSphere_Notifications_SportSphere_Users_RecipientUserId",
                        column: x => x.RecipientUserId,
                        principalTable: "SportSphere_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_Notifications_RecipientUserId_IsRead_CreatedOnUtc",
                table: "SportSphere_Notifications",
                columns: new[] { "RecipientUserId", "IsRead", "CreatedOnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_Notifications_RelatedApplicationId",
                table: "SportSphere_Notifications",
                column: "RelatedApplicationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SportSphere_Notifications");
        }
    }
}

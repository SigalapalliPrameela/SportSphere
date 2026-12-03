using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchStartAndEndDateTime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "MatchDate",
                table: "SportSphere_Matches",
                newName: "StartDateTime");

            migrationBuilder.AlterColumn<string>(
                name: "Venue",
                table: "SportSphere_Matches",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<DateTime>(
                name: "EndDateTime",
                table: "SportSphere_Matches",
                type: "datetime2",
                nullable: false
                );
            migrationBuilder.AddCheckConstraint(
                name: "CK_SportSphere_Matches_ValidSchedule",
                table: "SportSphere_Matches",
                sql: "[EndDateTime] > [StartDateTime]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SportSphere_Matches_ValidSchedule",
                table: "SportSphere_Matches");

            migrationBuilder.DropColumn(
                name: "EndDateTime",
                table: "SportSphere_Matches");

            migrationBuilder.RenameColumn(
                name: "StartDateTime",
                table: "SportSphere_Matches",
                newName: "MatchDate");

            migrationBuilder.AlterColumn<string>(
                name: "Venue",
                table: "SportSphere_Matches",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);
        }
    }
}

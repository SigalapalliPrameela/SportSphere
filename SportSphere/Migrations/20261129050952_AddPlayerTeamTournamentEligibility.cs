using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayerTeamTournamentEligibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AgeCategory",
                table: "SportSphere_Tournaments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "EligibilityDate",
                table: "SportSphere_Tournaments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GenderCategory",
                table: "SportSphere_Tournaments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "MaxPlayers",
                table: "SportSphere_Tournaments",
                type: "int",
                nullable: false,
                defaultValue: 25);

            migrationBuilder.AddColumn<int>(
                name: "MinPlayers",
                table: "SportSphere_Tournaments",
                type: "int",
                nullable: false,
                defaultValue: 11);

            migrationBuilder.AddColumn<int>(
                name: "AgeCategory",
                table: "SportSphere_Teams",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "GenderCategory",
                table: "SportSphere_Teams",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "DateOfBirth",
                table: "SportSphere_Players",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Gender",
                table: "SportSphere_Players",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AgeCategory",
                table: "SportSphere_Tournaments");

            migrationBuilder.DropColumn(
                name: "EligibilityDate",
                table: "SportSphere_Tournaments");

            migrationBuilder.DropColumn(
                name: "GenderCategory",
                table: "SportSphere_Tournaments");

            migrationBuilder.DropColumn(
                name: "MaxPlayers",
                table: "SportSphere_Tournaments");

            migrationBuilder.DropColumn(
                name: "MinPlayers",
                table: "SportSphere_Tournaments");

            migrationBuilder.DropColumn(
                name: "AgeCategory",
                table: "SportSphere_Teams");

            migrationBuilder.DropColumn(
                name: "GenderCategory",
                table: "SportSphere_Teams");

            migrationBuilder.DropColumn(
                name: "DateOfBirth",
                table: "SportSphere_Players");

            migrationBuilder.DropColumn(
                name: "Gender",
                table: "SportSphere_Players");
        }
    }
}

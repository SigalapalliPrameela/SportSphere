using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchPublicId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PublicId",
                table: "SportSphere_Matches",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_Matches_PublicId",
                table: "SportSphere_Matches",
                column: "PublicId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SportSphere_Matches_PublicId",
                table: "SportSphere_Matches");

            migrationBuilder.DropColumn(
                name: "PublicId",
                table: "SportSphere_Matches");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddClubPublicId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PublicId",
                table: "SportSphere_Clubs",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_Clubs_PublicId",
                table: "SportSphere_Clubs",
                column: "PublicId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SportSphere_Clubs_PublicId",
                table: "SportSphere_Clubs");

            migrationBuilder.DropColumn(
                name: "PublicId",
                table: "SportSphere_Clubs");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayerClubOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Add ClubId temporarily as nullable.
            migrationBuilder.AddColumn<int>(
                name: "ClubId",
                table: "SportSphere_Players",
                type: "int",
                nullable: true);

            // 2. Assign existing players to Hyderabad Football Club.
            migrationBuilder.Sql(
                "UPDATE [SportSphere_Players] SET [ClubId] = 6;");

            // 3. Make ClubId mandatory.
            migrationBuilder.AlterColumn<int>(
                name: "ClubId",
                table: "SportSphere_Players",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 4. Create an index for the foreign key.
            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_Players_ClubId",
                table: "SportSphere_Players",
                column: "ClubId");

            // 5. Establish the Player-Club foreign key.
            migrationBuilder.AddForeignKey(
                name: "FK_SportSphere_Players_SportSphere_Clubs_ClubId",
                table: "SportSphere_Players",
                column: "ClubId",
                principalTable: "SportSphere_Clubs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SportSphere_Players_SportSphere_Clubs_ClubId",
                table: "SportSphere_Players");

            migrationBuilder.DropIndex(
                name: "IX_SportSphere_Players_ClubId",
                table: "SportSphere_Players");

            migrationBuilder.DropColumn(
                name: "ClubId",
                table: "SportSphere_Players");
        }
    }
}

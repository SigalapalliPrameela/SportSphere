using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class ConvertPlayerSportToSportId : Migration
    {
        /// <inheritdoc />

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Add SportId temporarily as nullable.
            migrationBuilder.AddColumn<int>(
                name: "SportId",
                table: "SportSphere_Players",
                type: "int",
                nullable: true);

            // 2. Copy existing sport names into their corresponding IDs.
            migrationBuilder.Sql(@"
        UPDATE Players
        SET SportId = Sports.Id
        FROM SportSphere_Players AS Players
        INNER JOIN SportSphere_Sports AS Sports
            ON Sports.Name = Players.Sport;
    ");

            // 3. Stop migration if any player could not be mapped.
            migrationBuilder.Sql(@"
        IF EXISTS (
            SELECT 1
            FROM SportSphere_Players
            WHERE SportId IS NULL
        )
        BEGIN
            THROW 51000,
                'Migration stopped: one or more player sports could not be mapped.',
                1;
        END
    ");

            // 4. Make SportId mandatory after successful mapping.
            migrationBuilder.AlterColumn<int>(
                name: "SportId",
                table: "SportSphere_Players",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 5. Remove the old text column only after preserving its data.
            migrationBuilder.DropColumn(
                name: "Sport",
                table: "SportSphere_Players");

            // 6. Create index for the foreign key.
            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_Players_SportId",
                table: "SportSphere_Players",
                column: "SportId");

            // 7. Establish the foreign key relationship.
            migrationBuilder.AddForeignKey(
                name: "FK_SportSphere_Players_SportSphere_Sports_SportId",
                table: "SportSphere_Players",
                column: "SportId",
                principalTable: "SportSphere_Sports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 1. Remove the foreign key and index.
            migrationBuilder.DropForeignKey(
                name: "FK_SportSphere_Players_SportSphere_Sports_SportId",
                table: "SportSphere_Players");

            migrationBuilder.DropIndex(
                name: "IX_SportSphere_Players_SportId",
                table: "SportSphere_Players");

            // 2. Recreate the old text column.
            migrationBuilder.AddColumn<string>(
                name: "Sport",
                table: "SportSphere_Players",
                type: "nvarchar(max)",
                nullable: true);

            // 3. Restore sport names from the Sports table.
            migrationBuilder.Sql(@"
        UPDATE Players
        SET Sport = Sports.Name
        FROM SportSphere_Players AS Players
        INNER JOIN SportSphere_Sports AS Sports
            ON Sports.Id = Players.SportId;
    ");

            // 4. Ensure every player has a restored sport name.
            migrationBuilder.Sql(@"
        IF EXISTS (
            SELECT 1
            FROM SportSphere_Players
            WHERE Sport IS NULL
        )
        BEGIN
            THROW 51001,
                'Rollback stopped: one or more player sports could not be restored.',
                1;
        END
    ");

            migrationBuilder.AlterColumn<string>(
                name: "Sport",
                table: "SportSphere_Players",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            // 5. Remove the new foreign key column.
            migrationBuilder.DropColumn(
                name: "SportId",
                table: "SportSphere_Players");
        }

    }
}

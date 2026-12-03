using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddNormalizedSportName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Add the column temporarily as nullable.
            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "SportSphere_Sports",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            // 2. Populate normalized names for ALL existing sports.
            migrationBuilder.Sql(@"
        UPDATE SportSphere_Sports
        SET NormalizedName = UPPER(
            REPLACE(
                REPLACE(
                    REPLACE(
                        REPLACE(Name, ' ', ''),
                        CHAR(9), ''
                    ),
                    CHAR(10), ''
                ),
                CHAR(13), ''
            )
        );
    ");

            // 3. Make the column mandatory after populating existing rows.
            migrationBuilder.AlterColumn<string>(
                name: "NormalizedName",
                table: "SportSphere_Sports",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            // 4. Update the existing seeded Football record.
            migrationBuilder.UpdateData(
                table: "SportSphere_Sports",
                keyColumn: "Id",
                keyValue: 1,
                column: "NormalizedName",
                value: "FOOTBALL");

            // 5. Enforce uniqueness at database level.
            migrationBuilder.CreateIndex(
                name: "IX_SportSphere_Sports_NormalizedName",
                table: "SportSphere_Sports",
                column: "NormalizedName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SportSphere_Sports_NormalizedName",
                table: "SportSphere_Sports");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "SportSphere_Sports");
        }
    }
}

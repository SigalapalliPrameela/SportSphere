using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportSphere.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentLifecycleFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Initially add the deadline as nullable.
            migrationBuilder.AddColumn<DateTime>(
                name: "RegistrationDeadline",
                table: "SportSphere_Tournaments",
                type: "datetime2",
                nullable: true);

            // Existing tournaments get a deadline one day
            // before their scheduled start date.
            migrationBuilder.Sql(@"
        UPDATE [SportSphere_Tournaments]
        SET [RegistrationDeadline] =
            DATEADD(DAY, -1, [StartDate]);
    ");

            // Convert the deadline column to non-nullable.
            migrationBuilder.AlterColumn<DateTime>(
                name: "RegistrationDeadline",
                table: "SportSphere_Tournaments",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            // Existing tournaments receive Draft status (0).
            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "SportSphere_Tournaments",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RegistrationDeadline",
                table: "SportSphere_Tournaments");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "SportSphere_Tournaments");
        }
    }
}

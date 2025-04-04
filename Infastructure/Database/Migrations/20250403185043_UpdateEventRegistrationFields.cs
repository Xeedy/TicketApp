using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Application.Infastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class UpdateEventRegistrationFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ExactSeats",
                table: "Events",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegistrationType",
                table: "Events",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Free");

            migrationBuilder.AddColumn<int>(
                name: "SeatsRangeMax",
                table: "Events",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SeatsRangeMin",
                table: "Events",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SeatsType",
                table: "Events",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExactSeats",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "RegistrationType",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "SeatsRangeMax",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "SeatsRangeMin",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "SeatsType",
                table: "Events");
        }
    }
}

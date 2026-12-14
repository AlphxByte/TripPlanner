using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripPlanner.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserTripTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Trips_AspNetUsers_id_organizer",
                table: "Trips");

            migrationBuilder.AlterColumn<string>(
                name: "id_organizer",
                table: "Trips",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateTable(
                name: "UsersTrips",
                columns: table => new
                {
                    id_user = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    id_trip = table.Column<int>(type: "int", nullable: false),
                    joined_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsersTrips", x => new { x.id_user, x.id_trip })
                        .Annotation("SqlServer:Clustered", false);
                    table.ForeignKey(
                        name: "FK_UsersTrips_AspNetUsers_id_user",
                        column: x => x.id_user,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UsersTrips_Trips_id_trip",
                        column: x => x.id_trip,
                        principalTable: "Trips",
                        principalColumn: "id_trip",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UsersTrips_id_trip",
                table: "UsersTrips",
                column: "id_trip");

            migrationBuilder.AddForeignKey(
                name: "FK_Trips_AspNetUsers_id_organizer",
                table: "Trips",
                column: "id_organizer",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Trips_AspNetUsers_id_organizer",
                table: "Trips");

            migrationBuilder.DropTable(
                name: "UsersTrips");

            migrationBuilder.AlterColumn<string>(
                name: "id_organizer",
                table: "Trips",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Trips_AspNetUsers_id_organizer",
                table: "Trips",
                column: "id_organizer",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

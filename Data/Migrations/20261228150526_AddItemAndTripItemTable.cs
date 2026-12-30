using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripPlanner.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddItemAndTripItemTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Items",
                columns: table => new
                {
                    id_item = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Items", x => x.id_item);
                });

            migrationBuilder.CreateTable(
                name: "TripsItems",
                columns: table => new
                {
                    id_item = table.Column<int>(type: "int", nullable: false),
                    id_trip = table.Column<int>(type: "int", nullable: false),
                    id_user_ready = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    is_ready = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TripsItems", x => new { x.id_item, x.id_trip });
                    table.ForeignKey(
                        name: "FK_TripsItems_AspNetUsers_id_user_ready",
                        column: x => x.id_user_ready,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TripsItems_Items_id_item",
                        column: x => x.id_item,
                        principalTable: "Items",
                        principalColumn: "id_item",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TripsItems_Trips_id_trip",
                        column: x => x.id_trip,
                        principalTable: "Trips",
                        principalColumn: "id_trip",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TripsItems_id_trip",
                table: "TripsItems",
                column: "id_trip");

            migrationBuilder.CreateIndex(
                name: "IX_TripsItems_id_user_ready",
                table: "TripsItems",
                column: "id_user_ready");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TripsItems");

            migrationBuilder.DropTable(
                name: "Items");
        }
    }
}

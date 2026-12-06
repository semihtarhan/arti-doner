using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtiDoner.Migrations
{
    /// <inheritdoc />
    public partial class AddTableReservation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GuestCount",
                table: "PickupOrders",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TableNumber",
                table: "PickupOrders",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GuestCount",
                table: "PickupOrders");

            migrationBuilder.DropColumn(
                name: "TableNumber",
                table: "PickupOrders");
        }
    }
}

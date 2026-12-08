using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtiDoner.Migrations
{
    /// <inheritdoc />
    public partial class AddKvkkConsentAndRetention : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AnonymizedAt",
                table: "PickupOrders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "KvkkAcceptedAt",
                table: "PickupOrders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "KvkkIpHash",
                table: "PickupOrders",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "KvkkVersion",
                table: "PickupOrders",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PickupOrders_IsEmailVerified_AnonymizedAt_CreatedAt",
                table: "PickupOrders",
                columns: new[] { "IsEmailVerified", "AnonymizedAt", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PickupOrders_IsEmailVerified_AnonymizedAt_CreatedAt",
                table: "PickupOrders");

            migrationBuilder.DropColumn(
                name: "AnonymizedAt",
                table: "PickupOrders");

            migrationBuilder.DropColumn(
                name: "KvkkAcceptedAt",
                table: "PickupOrders");

            migrationBuilder.DropColumn(
                name: "KvkkIpHash",
                table: "PickupOrders");

            migrationBuilder.DropColumn(
                name: "KvkkVersion",
                table: "PickupOrders");
        }
    }
}

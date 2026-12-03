using System;
using CCOS.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CCOS.Data.Migrations
{
    /// <summary>
    /// CAR-122: who removed a product, event or venue and when, and who last changed an order's
    /// status and when. Every new column is optional, so rows that are already there stay as they are.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261201183000_AddRemovedByAndStatusChangedBy")]
    public class AddRemovedByAndStatusChangedBy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RemovedByName",
                table: "Products",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RemovedAtUtc",
                table: "Products",
                type: "timestamp(0) with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RemovedByName",
                table: "Events",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RemovedAtUtc",
                table: "Events",
                type: "timestamp(0) with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RemovedByName",
                table: "Venues",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RemovedAtUtc",
                table: "Venues",
                type: "timestamp(0) with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StatusChangedByName",
                table: "Orders",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StatusChangedAtUtc",
                table: "Orders",
                type: "timestamp(0) with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RemovedByName",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "RemovedAtUtc",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "RemovedByName",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "RemovedAtUtc",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "RemovedByName",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "RemovedAtUtc",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "StatusChangedByName",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "StatusChangedAtUtc",
                table: "Orders");
        }
    }
}

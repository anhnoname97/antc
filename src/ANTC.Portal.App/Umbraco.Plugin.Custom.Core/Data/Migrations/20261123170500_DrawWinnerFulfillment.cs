using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbraco.Plugin.Custom.Core.Data.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(AppDbContext))]
    [Migration("20261123170500_DrawWinnerFulfillment")]
    public partial class DrawWinnerFulfillment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "fulfillment_status",
                table: "draw_winner",
                type: "TEXT",
                maxLength: 30,
                nullable: false,
                defaultValue: "pending");

            migrationBuilder.AddColumn<string>(
                name: "delivery_type",
                table: "draw_winner",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tracking_code",
                table: "draw_winner",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "recipient_address",
                table: "draw_winner",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "bank_account_info",
                table: "draw_winner",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "fulfillment_notes",
                table: "draw_winner",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "fulfilled_at",
                table: "draw_winner",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "fulfilled_by",
                table: "draw_winner",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "fulfillment_updated_at",
                table: "draw_winner",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "fulfillment_status", table: "draw_winner");
            migrationBuilder.DropColumn(name: "delivery_type", table: "draw_winner");
            migrationBuilder.DropColumn(name: "tracking_code", table: "draw_winner");
            migrationBuilder.DropColumn(name: "recipient_address", table: "draw_winner");
            migrationBuilder.DropColumn(name: "bank_account_info", table: "draw_winner");
            migrationBuilder.DropColumn(name: "fulfillment_notes", table: "draw_winner");
            migrationBuilder.DropColumn(name: "fulfilled_at", table: "draw_winner");
            migrationBuilder.DropColumn(name: "fulfilled_by", table: "draw_winner");
            migrationBuilder.DropColumn(name: "fulfillment_updated_at", table: "draw_winner");
        }
    }
}

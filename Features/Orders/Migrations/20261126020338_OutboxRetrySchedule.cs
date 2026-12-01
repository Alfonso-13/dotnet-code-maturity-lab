using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotnetCodeMaturityLab.Features.Orders.Migrations
{
    /// <inheritdoc />
    public partial class OutboxRetrySchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeadLetteredAtUtc",
                table: "OrderOutbox",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextAttemptAtUtc",
                table: "OrderOutbox",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeadLetteredAtUtc",
                table: "OrderOutbox");

            migrationBuilder.DropColumn(
                name: "NextAttemptAtUtc",
                table: "OrderOutbox");
        }
    }
}

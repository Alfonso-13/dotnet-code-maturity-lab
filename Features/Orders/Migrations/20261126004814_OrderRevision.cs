using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotnetCodeMaturityLab.Features.Orders.Migrations
{
    /// <inheritdoc />
    public partial class OrderRevision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "Revision",
                table: "Orders",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Revision",
                table: "Orders");
        }
    }
}

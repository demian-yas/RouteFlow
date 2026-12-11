using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RouteFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RouteWaypoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WaypointsJson",
                table: "delivery_routes",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WaypointsJson",
                table: "delivery_routes");
        }
    }
}

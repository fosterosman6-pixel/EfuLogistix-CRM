using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EfuCrm.Data.Migrations
{
    /// <inheritdoc />
    public partial class Update202611290701 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_RouteNeeds_Route_VehicleType",
                table: "RouteNeeds",
                columns: new[] { "Route", "VehicleType" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RouteNeeds_Route_VehicleType",
                table: "RouteNeeds");
        }
    }
}

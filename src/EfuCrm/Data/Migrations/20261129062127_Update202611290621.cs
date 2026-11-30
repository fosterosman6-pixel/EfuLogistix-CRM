using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EfuCrm.Data.Migrations
{
    /// <inheritdoc />
    public partial class Update202611290621 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Channel",
                table: "SmsCampaigns",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "AppPeople",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    App = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    JoinedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastActiveAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Count = table.Column<int>(type: "int", nullable: false),
                    MessagesConsent = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppPeople", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppStats",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    App = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Value = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppStats", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppSyncStates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    App = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LastSuccessAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastTryAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSyncStates", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppPeople_App_Phone",
                table: "AppPeople",
                columns: new[] { "App", "Phone" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppPeople_Phone",
                table: "AppPeople",
                column: "Phone");

            migrationBuilder.CreateIndex(
                name: "IX_AppStats_App_Day_Key",
                table: "AppStats",
                columns: new[] { "App", "Day", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppSyncStates_App",
                table: "AppSyncStates",
                column: "App",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppPeople");

            migrationBuilder.DropTable(
                name: "AppStats");

            migrationBuilder.DropTable(
                name: "AppSyncStates");

            migrationBuilder.DropColumn(
                name: "Channel",
                table: "SmsCampaigns");
        }
    }
}

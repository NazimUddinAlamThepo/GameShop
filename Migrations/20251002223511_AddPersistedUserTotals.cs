using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TechHub.Migrations
{
    /// <inheritdoc />
    public partial class AddPersistedUserTotals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PersistedTotalProfit",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PersistedTotalSpent",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "PersistedUserTier",
                table: "AspNetUsers",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PersistedTotalProfit",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PersistedTotalSpent",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PersistedUserTier",
                table: "AspNetUsers");
        }
    }
}

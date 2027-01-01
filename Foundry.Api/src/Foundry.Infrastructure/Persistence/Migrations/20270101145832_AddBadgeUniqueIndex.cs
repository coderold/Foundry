using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Foundry.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBadgeUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Badges_UserId",
                table: "Badges");

            migrationBuilder.CreateIndex(
                name: "IX_Badges_UserId_Type",
                table: "Badges",
                columns: new[] { "UserId", "Type" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Badges_UserId_Type",
                table: "Badges");

            migrationBuilder.CreateIndex(
                name: "IX_Badges_UserId",
                table: "Badges",
                column: "UserId");
        }
    }
}

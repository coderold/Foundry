using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Foundry.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStreakLastPenaltyDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "LastPenaltyDateLocal",
                table: "StreakRecords",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastPenaltyDateLocal",
                table: "StreakRecords");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sporty.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupEndAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EndAt",
                table: "Groups",
                type: "timestamp without time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndAt",
                table: "Groups");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sporty.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupEvenPlayerRequirement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "RequireEvenPlayerCount",
                table: "Groups",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequireEvenPlayerCount",
                table: "Groups");
        }
    }
}

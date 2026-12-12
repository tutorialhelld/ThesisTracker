using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ThesisTracker.Migrations
{
    /// <inheritdoc />
    public partial class GroupSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "CapstoneDocuments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Pending");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "CapstoneDocuments");
        }
    }
}

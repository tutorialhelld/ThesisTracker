using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ThesisTracker.Migrations
{
    /// <inheritdoc />
    public partial class InstructorBugFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AdviserId",
                table: "CapstoneProjects",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CapstoneProjects_AdviserId",
                table: "CapstoneProjects",
                column: "AdviserId");

            migrationBuilder.AddForeignKey(
                name: "FK_CapstoneProjects_Users_AdviserId",
                table: "CapstoneProjects",
                column: "AdviserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CapstoneProjects_Users_AdviserId",
                table: "CapstoneProjects");

            migrationBuilder.DropIndex(
                name: "IX_CapstoneProjects_AdviserId",
                table: "CapstoneProjects");

            migrationBuilder.DropColumn(
                name: "AdviserId",
                table: "CapstoneProjects");
        }
    }
}

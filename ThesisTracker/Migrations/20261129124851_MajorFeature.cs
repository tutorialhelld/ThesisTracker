using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ThesisTracker.Migrations
{
    /// <inheritdoc />
    public partial class MajorFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CapstoneProjects_Users_OwnerId",
                table: "CapstoneProjects");

            migrationBuilder.CreateTable(
                name: "CapstoneDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CapstoneProjectId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DocumentType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    FileContent = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CapstoneDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CapstoneDocuments_CapstoneProjects_CapstoneProjectId",
                        column: x => x.CapstoneProjectId,
                        principalTable: "CapstoneProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CapstoneDocuments_CapstoneProjectId",
                table: "CapstoneDocuments",
                column: "CapstoneProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_CapstoneProjects_Users_OwnerId",
                table: "CapstoneProjects",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CapstoneProjects_Users_OwnerId",
                table: "CapstoneProjects");

            migrationBuilder.DropTable(
                name: "CapstoneDocuments");

            migrationBuilder.AddForeignKey(
                name: "FK_CapstoneProjects_Users_OwnerId",
                table: "CapstoneProjects",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

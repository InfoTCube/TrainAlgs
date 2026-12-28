using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace API.Data.Migrations
{
    /// <inheritdoc />
    public partial class CompetitionSolutions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CompetitionId",
                table: "Solutions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Solutions_CompetitionId",
                table: "Solutions",
                column: "CompetitionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Solutions_Competitions_CompetitionId",
                table: "Solutions",
                column: "CompetitionId",
                principalTable: "Competitions",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Solutions_Competitions_CompetitionId",
                table: "Solutions");

            migrationBuilder.DropIndex(
                name: "IX_Solutions_CompetitionId",
                table: "Solutions");

            migrationBuilder.DropColumn(
                name: "CompetitionId",
                table: "Solutions");
        }
    }
}

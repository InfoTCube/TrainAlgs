using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace API.Data.Migrations
{
    /// <inheritdoc />
    public partial class UniqueNameTagsAndTestMemory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Memory",
                table: "TestSolutions",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // Tags used to be generated without checking unverified tasks, so duplicates may exist. The oldest task keeps its tag.
            migrationBuilder.Sql("""
                UPDATE AlgTasks SET NameTag = NameTag || '-' || Id
                WHERE Id NOT IN (SELECT MIN(Id) FROM AlgTasks GROUP BY NameTag);
                """);

            migrationBuilder.CreateIndex(
                name: "IX_AlgTasks_NameTag",
                table: "AlgTasks",
                column: "NameTag",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AlgTasks_NameTag",
                table: "AlgTasks");

            migrationBuilder.DropColumn(
                name: "Memory",
                table: "TestSolutions");
        }
    }
}

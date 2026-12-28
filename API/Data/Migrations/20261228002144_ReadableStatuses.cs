using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace API.Data.Migrations
{
    /// <summary>Old statuses only told about the example tests. Same rules as Judge.Summarize.</summary>
    public partial class ReadableStatuses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE Solutions SET Status = CASE
                    WHEN Points >= 100 THEN 'Accepted'
                    WHEN Points > 0 THEN 'Partially accepted'
                    ELSE COALESCE((
                        SELECT test.Status FROM TestSolutions test JOIN TestGroupSolutions grp ON grp.Id = test.TestGroupId
                        WHERE grp.SolutionId = Solutions.Id AND test.Status <> 'Ok'
                        ORDER BY grp.Number = 0, grp.Number, test.Number LIMIT 1), 'Wrong answer')
                    END
                WHERE Status LIKE 'Preliminary checking%';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The old texts are gone, and the older version shows any text.
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace API.Data.Migrations
{
    /// <inheritdoc />
    public partial class DailyTaskId : Migration
    {
        // By hand, as the generated version would give every existing row the same Id
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => Rebuild(migrationBuilder,
            """
            "Id" INTEGER NOT NULL CONSTRAINT "PK_DailyTasks" PRIMARY KEY AUTOINCREMENT,
            "Date" TEXT NOT NULL,
            """,
            """CREATE UNIQUE INDEX "IX_DailyTasks_Date" ON "DailyTasks" ("Date");""");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => Rebuild(migrationBuilder,
            """
            "Date" TEXT NOT NULL CONSTRAINT "PK_DailyTasks" PRIMARY KEY,
            """);

        private static void Rebuild(MigrationBuilder migrationBuilder, string key, string index = "") => migrationBuilder.Sql($"""
            CREATE TABLE "DailyTasksNew" (
            {key}
            "TaskId" INTEGER NOT NULL,
            CONSTRAINT "FK_DailyTasks_AlgTasks_TaskId" FOREIGN KEY ("TaskId") REFERENCES "AlgTasks" ("Id") ON DELETE CASCADE);
            INSERT INTO "DailyTasksNew" ("Date", "TaskId") SELECT "Date", "TaskId" FROM "DailyTasks" ORDER BY "Date";
            DROP TABLE "DailyTasks";
            ALTER TABLE "DailyTasksNew" RENAME TO "DailyTasks";
            CREATE INDEX "IX_DailyTasks_TaskId" ON "DailyTasks" ("TaskId");
            {index}
            """);
    }
}

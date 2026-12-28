using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.RateLimiting;
using System.Threading.Tasks;
using API.Data;
using API.DTOs;
using API.Entities;
using API.Helpers;
using API.Services;
using API.SignalR;
using FakeItEasy;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace API.Tests;

/// <summary>Repositories and mappers against a real, migrated SQLite database.</summary>
public sealed class ApiTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;
    private readonly DataContext _context;
    private readonly AppUser _user = new() { UserName = "ann", NormalizedUserName = "ANN" };

    public ApiTests()
    {
        _connection.Open();
        _services = new ServiceCollection().AddDbContext<DataContext>(o => o.UseSqlite(_connection)).AddSingleton(A.Fake<IHubContext<PresenceHub>>()).AddScoped<Duels>().BuildServiceProvider();
        _context = _services.CreateScope().ServiceProvider.GetRequiredService<DataContext>();
    }

    public void Dispose()
    {
        _services.Dispose();
        _connection.Dispose();
    }

    private AlgTask NewTask(string tag, bool verified = true) => new()
    {
        Name = "Sum it", NameTag = tag, Verified = verified, Author = _user, TimeLimit = 1000, MemoryLimit = 64,
        TestGroups = [new TestGroup { Number = 0, Points = 40, Tests = [new Test { Number = 1, Input = "1", Output = "1" }] }]
    };

    private Solution NewSolution(AlgTask task, int points = 0, string status = "Accepted") =>
        new() { Task = task, Author = _user, Code = "secret", Language = "C++", Points = points, Status = status };

    private async Task Save(params object[] entities)
    {
        await _context.Database.MigrateAsync();
        _context.AddRange(entities);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Migration_RenamesDuplicateTags()
    {
        await _context.GetService<IMigrator>().MigrateAsync("20240822131534_CompetitionsParticipants");
        await _context.Database.ExecuteSqlRawAsync("""
            INSERT INTO AspNetUsers (Id, Created, LastActive, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES (1, '2024-01-01', '2024-01-01', 0, 0, 0, 0, 0);
            INSERT INTO AlgTasks (Id, NameTag, AuthorId, TimeLimit, MemoryLimit, Verified)
            VALUES (1, 'SUM', 1, 1, 1, 0), (2, 'SUM', 1, 1, 1, 0), (3, 'MAX', 1, 1, 1, 0);
            """);

        await _context.Database.MigrateAsync();

        (await _context.Tasks.OrderBy(t => t.Id).Select(t => t.NameTag).ToListAsync()).Should().Equal("SUM", "SUM-2", "MAX");
    }

    [Fact]
    public async Task Migration_KeepsTasksOfTheDay()
    {
        await _context.GetService<IMigrator>().MigrateAsync("20261228004926_Duels");
        await _context.Database.ExecuteSqlRawAsync("""
            INSERT INTO AspNetUsers (Id, Created, LastActive, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES (1, '2024-01-01', '2024-01-01', 0, 0, 0, 0, 0);
            INSERT INTO AlgTasks (Id, NameTag, AuthorId, TimeLimit, MemoryLimit, Verified, Tags) VALUES (1, 'SUM', 1, 1, 1, 0, '[]'), (2, 'MAX', 1, 1, 1, 0, '[]');
            INSERT INTO DailyTasks (Date, TaskId) VALUES ('2026-12-27', 2), ('2026-12-28', 1);
            """);

        await _context.Database.MigrateAsync();

        (await _context.DailyTasks.OrderBy(d => d.Id).Select(d => new { d.Date.Day, d.TaskId }).ToListAsync())
            .Should().Equal(new { Day = 27, TaskId = 2 }, new { Day = 28, TaskId = 1 });
    }

    [Fact]
    public void TokenKey_IsMadeOnceAndKept()
    {
        var folder = System.IO.Directory.CreateTempSubdirectory();
        try
        {
            var environment = A.Fake<Microsoft.Extensions.Hosting.IHostEnvironment>();
            A.CallTo(() => environment.ContentRootPath).Returns(folder.FullName);
            var key = new TokenKey(environment).Key.Key;
            key.Should().HaveCount(64).And.Contain(b => b != 0);
            new TokenKey(environment).Key.Key.Should().Equal(key);
        }
        finally { folder.Delete(recursive: true); }
    }

    [Theory]
    [InlineData(null, null, 1, 25)]
    [InlineData(-5, 1000, 1, 50)]
    [InlineData(2, 0, 2, 1)]
    public async Task Paging_StaysInRange(int? page, int? size, int expectedPage, int expectedSize)
    {
        await Save(NewTask("SUM"));
        var list = await PagedList<AlgTask>.CreateAsync(_context.Tasks, new ElementParams { PageNumber = page, PageSize = size });
        (list.CurrentPage, list.PageSize, list.TotalCount).Should().Be((expectedPage, expectedSize, 1));
    }

    [Fact]
    public async Task Migration_MakesOldStatusesReadable()
    {
        var task = NewTask("SUM");
        const string old = "Preliminary checking: Ok";
        var slow = NewSolution(task, 0, old);
        slow.TestGroups = [new() { Number = 0, Tests = [new() { Number = 1, Status = "Wrong answer" }] }, new() { Number = 1, Tests = [new() { Number = 1, Status = "Time limit exceeded" }] }];
        await Save(NewSolution(task, 100, old), NewSolution(task, 30, old), slow, NewSolution(task, 0, Solution.Pending));
        // It only changes data, so it can simply run again
        await _context.Database.ExecuteSqlRawAsync("DELETE FROM __EFMigrationsHistory WHERE MigrationId LIKE '%ReadableStatuses'");

        await _context.Database.MigrateAsync();

        (await _context.Solutions.OrderBy(s => s.Id).Select(s => s.Status).ToListAsync())
            .Should().Equal("Accepted", "Partially accepted", "Time limit exceeded", Solution.Pending);
    }

    [Fact]
    public async Task NameTags_SkipUnverifiedAndUnsavedTasks()
    {
        await Save(NewTask("SUM", verified: false));
        var repository = new TaskRepository(_context);

        (await repository.GenerateNameTagAsync("Sum it")).Should().Be("SUM1");
        await repository.AddTaskAsync(new AlgTask { NameTag = "SUM1" });
        (await repository.GenerateNameTagAsync("summary")).Should().Be("SUM2");
    }

    [Fact]
    public async Task ListedTasks_ComputeStatistics()
    {
        var task = NewTask("SUM");
        await Save(NewSolution(task, 100), NewSolution(task, 50), NewSolution(task, 0), NewTask("NEW"),
            new Rating { Task = task, User = _user, Rate = 5 }, new Rating { Task = task, User = _user, Rate = 4 }, new Rating { Task = task, User = _user, Rate = 4 });

        var tasks = await new TaskRepository(_context).GetTasksAsync(new TaskParams());

        var sum = tasks.Single(t => t.NameTag == "SUM");
        sum.Submissions.Should().Be(3);
        sum.AverageResult.Should().Be(50);
        sum.CorrectPercent.Should().Be(33);
        sum.Rating.Should().BeApproximately(4.33, 0.01);
        sum.AuthorUsername.Should().Be("ann");
        tasks.Single(t => t.NameTag == "NEW").Should().BeEquivalentTo(new { Submissions = 0, AverageResult = 0, CorrectPercent = 0, Rating = 0.0 });
    }

    [Fact]
    public async Task Tasks_AreFoundByNameAndTag()
    {
        var (sum, max) = (NewTask("SUM"), NewTask("MAX"));
        (sum.Tags, max.Tags, max.Name) = (["math", "dp"], ["dp"], "100% Maximum");
        await Save(sum, max);
        async Task<string> Find(string? search, string? tag = null) => string.Join(",",
            (await new TaskRepository(_context).GetTasksForUserAsync(new TaskParams { Search = search, Tag = tag }, "ann")).Select(t => t.NameTag));

        (await Find(" sum ")).Should().Be("SUM");
        (await Find("MAXI")).Should().Be("MAX");
        (await Find("%")).Should().Be("MAX");
        (await Find(null, "dp")).Should().Be("SUM,MAX");
        (await Find("sum", "math")).Should().Be("SUM");
        (await Find("max", "math")).Should().BeEmpty();
    }

    [Fact]
    public async Task DailyTask_StaysTheSameAllDayAndCountsStreaks()
    {
        var (a, b) = (NewTask("AAA"), NewTask("BBB"));
        await Save(a, b, NewTask("NEW", verified: false));
        var repository = new TaskRepository(_context);
        var today = new DateOnly(2026, 12, 28);
        Task<DailyTaskDto> Get(int day, string? user = "ann") => repository.GetDailyTaskAsync(user!, today.AddDays(day));
        async Task Solve(int day, int solvedDaysLater = 0)
        {
            var tag = (await Get(day)).NameTag;
            _context.Add(new Solution
            {
                TaskId = (tag == "AAA" ? a : b).Id, AuthorId = _user.Id, Points = 100, Date = today.AddDays(day + solvedDaysLater).ToDateTime(new TimeOnly(12, 0))
            });
            await _context.SaveChangesAsync();
        }

        var first = await Get(-3);
        (await Get(-3, null)).NameTag.Should().Be(first.NameTag);
        (await Get(-2)).NameTag.Should().NotBe(first.NameTag, "every task gets its day");
        await Solve(-3, solvedDaysLater: 9); // too late
        await Solve(-2);
        await Solve(-1);
        (await Get(0)).Should().BeEquivalentTo(new { SolvedToday = false, Streak = 2 });
        await Solve(0);
        (await Get(0)).Should().BeEquivalentTo(new { SolvedToday = true, Streak = 3 });
        (await Get(2)).Streak.Should().Be(0);
    }

    [Fact]
    public async Task Map_GoesFromTheEasiest()
    {
        await Save(NewSolution(NewTask("BAD"), 10), NewSolution(NewTask("EAS"), 100), NewTask("NEW", verified: false));
        (await new TaskRepository(_context).GetMapAsync("ann")).Select(t => (t.NameTag, t.Solved)).Should().Equal(("EAS", true), ("BAD", false));
        (await new TaskRepository(_context).GetMapAsync(null!)).Should().OnlyContain(t => !t.Solved);
    }

    [Fact]
    public async Task CanRate_OnlyOnceAndOnlyWhenSolved()
    {
        var (solved, failed) = (NewTask("AAA"), NewTask("BBB"));
        await Save(NewSolution(solved, 100), NewSolution(failed, 50));
        var repository = new TaskRepository(_context);

        (await repository.CanRateTaskAsync(_user, "AAA")).Should().BeTrue();
        (await repository.CanRateTaskAsync(_user, "BBB")).Should().BeFalse();
        (await repository.CanRateTaskAsync(_user, "missing")).Should().BeFalse();

        _context.Add(new Rating { TaskId = solved.Id, UserId = _user.Id, Rate = 5 });
        await _context.SaveChangesAsync();
        (await repository.CanRateTaskAsync(_user, "AAA")).Should().BeFalse();
    }

    [Fact]
    public void SubmissionsLimit_IsSeparateForEachUser()
    {
        using var limiter = PartitionedRateLimiter.Create<HttpContext, string>(RateLimits.ForSubmissions);
        int Accepted(string name) => Enumerable.Range(0, 8).Count(_ => limiter.AttemptAcquire(new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, name)]))
        }).IsAcquired);

        Accepted("ann").Should().Be(5);
        Accepted("bob").Should().Be(5);
    }

    [Fact]
    public async Task ListsNeverContainCode()
    {
        await Save(NewSolution(NewTask("SUM"), 100));

        var solutions = await new SolutionRepository(_context).GetSolutionsForUserAsync("ann", new ElementParams());

        solutions.Should().ContainSingle().Which.AlgTaskName.Should().Be("Sum it");
        typeof(ListedSolutionDto).GetProperty("Code").Should().BeNull();
        typeof(TaskDto).GetProperty("Solutions").Should().BeNull();
    }

    [Fact]
    public async Task MemberAndSearch_Work()
    {
        await Save(NewSolution(NewTask("SUM"), 100), NewSolution(NewTask("MAX"), 20));
        var repository = new UserRepository(_context);

        (await repository.GetMemberAsync("ann")).GraphChart!.SolvedAllTime.Should().Be(1);
        (await repository.GetMemberAsync("nobody")).Should().BeNull();
        (await repository.SearchForMemberAsync(new ElementParams(), "an")).Should().ContainSingle().Which.isAdmin.Should().BeFalse();
    }

    [Fact]
    public async Task Leaderboard_RanksCurrentRatings()
    {
        AppUser NewUser(string name) => new() { UserName = name, NormalizedUserName = name.ToUpper() };
        var (bob, eve, zoe) = (NewUser("bob"), NewUser("eve"), NewUser("zoe"));
        var (first, second) = (new Competition { Organizer = zoe }, new Competition { Organizer = zoe });
        RatingChange Rated(AppUser user, Competition competition, int rating) => new() { User = user, Competition = competition, Rating = rating };
        await Save(second, Rated(_user, first, 1200), Rated(bob, first, 1050), Rated(eve, first, 900));
        _context.Add(new RatingChange { UserId = _user.Id, CompetitionId = second.Id, Rating = 1050 });
        await _context.SaveChangesAsync();
        async Task<IEnumerable<(int, string?, int)>> Page(int number, int size) =>
            (await new UserRepository(_context).GetLeaderboardAsync(new ElementParams { PageNumber = number, PageSize = size })).Select(r => (r.Place, r.Username, r.Rating));

        (await Page(1, 25)).Should().Equal((1, "ann", 1050), (1, "bob", 1050), (3, "eve", 900));
        (await Page(2, 2)).Should().Equal((3, "eve", 900));
    }

    [Fact]
    public async Task Admin_IsMadeOnlyFromAnExistingAccount()
    {
        _user.SecurityStamp = "x"; // the manager refuses to work without one
        await Save(_user);
        await using var services = new ServiceCollection().AddLogging().AddSingleton(_context).AddIdentityCore<AppUser>().AddRoles<AppRole>()
            .AddEntityFrameworkStores<DataContext>().Services.BuildServiceProvider();
        var users = services.GetRequiredService<UserManager<AppUser>>();
        await Seed.SeedRoles(services.GetRequiredService<RoleManager<AppRole>>());
        Task MakeAdmin(string? username) => Seed.MakeAdmin(users, username, NullLogger.Instance);

        await MakeAdmin(null);
        await MakeAdmin("");
        await MakeAdmin("nobody");
        (await users.GetUsersInRoleAsync("Admin")).Should().BeEmpty();
        await MakeAdmin("Ann");
        await MakeAdmin("ann"); // the next start
        (await users.GetUsersInRoleAsync("Admin")).Should().ContainSingle().Which.UserName.Should().Be("ann");
        (await _context.Users.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Member_SolvesEachTaskOnceOnTheFirstDay()
    {
        var task = NewTask("SUM");
        Solution Solve(AlgTask what, int daysAgo) { var solution = NewSolution(what, 100); solution.Date = DateTime.Today.AddDays(-daysAgo); return solution; }
        await Save(Solve(task, 1), Solve(task, 100), Solve(task, 100), Solve(NewTask("MAX"), 2));

        var chart = (await new UserRepository(_context).GetMemberAsync("ann")).GraphChart!;

        (chart.SolvedAllTime, chart.SolvedLastYear, chart.SolvedLastMonth).Should().Be((2, 2, 1));
        chart.Solutions!.Select(day => day.Item2).Should().Equal(1, 1);
    }

    [Fact]
    public async Task JudgeResult_IsSavedOnceAndAnnounced()
    {
        var solution = NewSolution(NewTask("SUM"), status: Solution.Pending);
        await Save(solution);
        var hub = A.Fake<IHubContext<PresenceHub>>();
        var queue = new JudgeQueue(new ConfigurationBuilder().Build(), _services.GetRequiredService<IServiceScopeFactory>(), hub, NullLogger<JudgeQueue>.Instance);
        JudgeResultDto Result(int points) => new()
        {
            SolutionId = solution.Id, Status = "Accepted", Points = points,
            TestGroups = [new TestGroupSolutionDto { Number = 0, Points = points, Tests = [new TestSolutionDto { Number = 1, Memory = 3, Status = "Ok" }] }]
        };

        await queue.SaveResultAsync(Result(40));
        await queue.SaveResultAsync(Result(0)); // duplicate delivery
        await queue.SaveResultAsync(new JudgeResultDto { SolutionId = 999 }); // deleted meanwhile

        var saved = (await new SolutionRepository(_context).GetSolutionByIdAsync(solution.Id)).ToDto();
        saved.Points.Should().Be(40);
        saved.TestGroups.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Points = 40, MaxPoints = 40 });
        saved.TestGroups!.Single().Tests!.Single().Should().BeEquivalentTo(new { Memory = 3, MemoryLimit = 64, TimeLimit = 1000 });
        A.CallTo(() => hub.Clients.User(_user.Id.ToString())).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public void GraphChart_CountsStreaksIncludingToday()
    {
        var today = new DateTime(2026, 12, 28);
        DateTime Day(int ago) => today.AddDays(-ago).AddHours(12);

        var chart = Mappers.ToGraphChart([Day(0), Day(0), Day(1), Day(100), Day(101), Day(102), Day(400), Day(401), Day(402), Day(403)], today.AddHours(13));

        chart.Solutions!.First().Should().Be(Tuple.Create("28.12.2026", 2));
        (chart.SolvedAllTime, chart.SolvedLastYear, chart.SolvedLastMonth).Should().Be((10, 6, 3));
        (chart.SolvedInRowAllTime, chart.SolvedInRowLastYear, chart.SolvedInRowLastMonth).Should().Be((4, 3, 2));
        Mappers.ToGraphChart([], today).SolvedInRowAllTime.Should().Be(0);
    }
}

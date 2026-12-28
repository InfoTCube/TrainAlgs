using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using API.Controllers;
using API.Data;
using API.DTOs;
using API.Entities;
using API.Helpers;
using API.Services;
using API.SignalR;
using FakeItEasy;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace API.Tests;

/// <summary>What people can see and do before, during and after a competition, with the real controllers and database.</summary>
public sealed class CompetitionTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private ServiceProvider _services = null!;
    private int _id;

    public async Task InitializeAsync()
    {
        _connection.Open();
        _services = new ServiceCollection().AddDbContext<DataContext>(o => o.UseSqlite(_connection)).AddSingleton(A.Fake<IHubContext<PresenceHub>>()).AddScoped<Duels>().BuildServiceProvider();
        await using var context = NewContext();
        await context.Database.MigrateAsync();
        AppUser NewUser(string name) => new() { UserName = name, NormalizedUserName = name.ToUpper() };
        context.AddRange(NewUser("ann"), NewUser("bob"), NewUser("eve"), NewUser("zoe"), NewUser("organizer"));
        await context.SaveChangesAsync();

        await As<CompetitionsController>("organizer").CreateCompetition(new NewCompetitionDto
        {
            Name = "Winter sprint", Description = "Go", SubmissionsLimit = 2, StartDate = DateTime.UtcNow.AddHours(1), EndDate = DateTime.UtcNow.AddHours(2),
            Tasks = [NewTask("Sum it"), NewTask("Summary")]
        });
        _id = await context.Competitions.Select(c => c.Id).SingleAsync();
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private static NewTaskDto NewTask(string name) => new()
    {
        Name = name, Content = "?", TimeLimit = 1000, MemoryLimit = 64,
        TestGroups = [new() { Number = 0, Tests = [new() { Number = 1 }] }, new() { Number = 1, Points = 100, Tests = [new() { Number = 1 }] }]
    };

    private DataContext NewContext() => _services.CreateScope().ServiceProvider.GetRequiredService<DataContext>();

    private T As<T>(string? username) where T : ControllerBase
    {
        var unitOfWork = new UnitOfWork(NewContext());
        ControllerBase controller = typeof(T).Name switch
        {
            nameof(CompetitionsController) => new CompetitionsController(unitOfWork),
            nameof(TasksController) => new TasksController(unitOfWork),
            nameof(ModeratorController) => new ModeratorController(unitOfWork),
            _ => new SolutionsController(unitOfWork, Queue(), _services.CreateScope().ServiceProvider.GetRequiredService<Duels>())
        };
        var identity = new ClaimsIdentity(username is null ? [] : [new Claim(ClaimTypes.Name, username)]);
        controller.ControllerContext = new() { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } };
        return (T)controller;
    }

    private JudgeQueue Queue() => new(new ConfigurationBuilder().Build(), _services.GetRequiredService<IServiceScopeFactory>(),
        A.Fake<IHubContext<PresenceHub>>(), NullLogger<JudgeQueue>.Instance);

    private T AsModerator<T>() where T : ControllerBase
    {
        var controller = As<T>("mod");
        controller.HttpContext.User.AddIdentity(new ClaimsIdentity([new Claim(ClaimTypes.Role, "Moderator")]));
        return controller;
    }

    private async Task Verify() => (await As<ModeratorController>("mod").VerifyCompetition(_id)).Should().BeOfType<NoContentResult>();

    private async Task Move(double startsInHours, double endsInHours)
    {
        await using var context = NewContext();
        var (start, end) = (DateTime.UtcNow.AddHours(startsInHours), DateTime.UtcNow.AddHours(endsInHours));
        await context.Competitions.ExecuteUpdateAsync(set => set.SetProperty(c => c.StartDate, start).SetProperty(c => c.EndDate, end));
    }

    private Task<ActionResult> Join(string username) => As<CompetitionsController>(username).Join(_id);

    private async Task<CompetitionDto> Get(string? username) => (await As<CompetitionsController>(username).GetCompetition(_id)).Value!;

    private async Task<bool> SeesTask(string? username) => (await As<TasksController>(username).GetTask("SUM")).Value is not null;

    /// <summary>Returns null when the submission was refused.</summary>
    private async Task<int?> Submit(string username, string tag, int points)
    {
        var answer = await As<SolutionsController>(username).AddSolution(new NewSolutionDto { AlgTaskTag = tag, Code = "x", Language = "C++" });
        if (answer.Result is not AcceptedResult) return null;

        await using var context = NewContext();
        var id = await context.Solutions.MaxAsync(s => s.Id);
        await Queue().SaveResultAsync(new JudgeResultDto
        {
            SolutionId = id, Status = points > 0 ? "Accepted" : "Wrong answer", Points = points,
            TestGroups = [new() { Number = 0, Tests = [new() { Number = 1, Status = "Ok" }] }, new() { Number = 1, Points = points, Tests = [new() { Number = 1, Status = "Wrong answer" }] }]
        });
        return id;
    }

    [Fact]
    public async Task BeforeTheStart_TasksAreSecret()
    {
        (await Join("ann")).Should().BeOfType<NotFoundObjectResult>("it isn't verified yet");
        await Verify();
        (await Join("ann")).Should().BeOfType<NoContentResult>();
        (await Join("ann")).Should().BeOfType<NoContentResult>("joining twice is harmless");
        (await Join("organizer")).Should().BeOfType<BadRequestObjectResult>();

        (await Get("ann")).Should().BeEquivalentTo(new { Tasks = (object?)null, Joined = true, Participants = 1 });
        (await Get(null)).Tasks.Should().BeNull();
        (await Get("organizer")).Tasks.Should().HaveCount(2);
        (await SeesTask("ann")).Should().BeFalse();
        (await SeesTask("organizer")).Should().BeTrue();
        (await Submit("ann", "SUM", 100)).Should().BeNull();
        (await new TaskRepository(NewContext()).GetTasksAsync(new TaskParams())).Should().BeEmpty();
    }

    [Fact]
    public async Task WhileItRuns_OnlyParticipantsPlayAndResultsAreSecret()
    {
        await Verify();
        await Join("ann");
        await Move(-1, 1);

        (await SeesTask("ann")).Should().BeTrue();
        (await SeesTask("eve")).Should().BeFalse();
        (await SeesTask(null)).Should().BeFalse();
        (await Get("eve")).Tasks.Should().BeNull();
        (await Submit("eve", "SUM", 100)).Should().BeNull();

        var id = await Submit("ann", "SUM", 100);
        var solution = (await As<SolutionsController>("ann").GetSolution(id!.Value)).Value!;
        solution.Points.Should().BeNull();
        solution.Status.Should().Be("Examples passed");
        solution.ResultsDate.Should().BeAfter(DateTime.UtcNow).And.BeIn(DateTimeKind.Utc);
        solution.TestGroups.Should().ContainSingle().Which.Number.Should().Be(0);
        (await As<SolutionsController>("eve").GetSolution(id.Value)).Result.Should().BeOfType<NotFoundResult>();

        // No other place gives the result away
        await using var context = NewContext();
        (await new SolutionRepository(context).GetSolutionsForUserAsync("ann", new ElementParams())).Single().Should().BeEquivalentTo(new { Points = (int?)null, Status = "Examples passed" });
        (await new UserRepository(context).GetMemberAsync("ann")).GraphChart!.SolvedAllTime.Should().Be(0);
        (await new TaskRepository(context).CanRateTaskAsync(await context.Users.SingleAsync(u => u.UserName == "ann"), "SUM")).Should().BeFalse();
        (await new TaskRepository(context).GetTasksAsync(new TaskParams())).Should().BeEmpty();
        (await As<CompetitionsController>("ann").GetRanking(_id)).Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task SubmissionsLimit_CountsEachTask()
    {
        await Verify();
        await Join("ann");
        await Move(-1, 1);

        await Submit("ann", "SUM", 0);
        (await As<TasksController>("ann").GetTask("SUM")).Value.Should().BeEquivalentTo(new { CompetitionId = _id, SubmissionsLeft = 1 });
        (await Get("ann")).Tasks!.Select(t => t.SubmissionsLeft).Should().Equal(1, 2);

        var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            As<SolutionsController>("ann").AddSolution(new NewSolutionDto { AlgTaskTag = "SUM", Code = "x", Language = "C++" })));
        answers.Count(a => a.Result is AcceptedResult).Should().Be(1);
        (await Submit("ann", "SUM1", 0)).Should().NotBeNull();
        (await Submit("organizer", "SUM", 0)).Should().NotBeNull("the organizer only tries the task out");
    }

    [Fact]
    public async Task AfterTheEnd_EverythingIsPublic()
    {
        await Verify();
        foreach (var name in new[] { "zoe", "eve", "bob", "ann" }) await Join(name);
        await Move(-1, 1);
        await Submit("ann", "SUM", 40);
        await Submit("ann", "SUM", 30);
        await Submit("ann", "SUM1", 60);
        await Submit("bob", "SUM", 0);
        await Submit("bob", "SUM", 100);
        await Submit("organizer", "SUM", 100);
        await using (var context = NewContext())
        {
            // ann: 40 points after 10 minutes, 60 after 70. bob: 100 points after 90, counted with one worse attempt.
            var submissions = await context.Solutions.Where(s => s.CompetitionId == _id).OrderBy(s => s.Id).ToListAsync();
            var start = DateTime.Now.AddHours(-2);
            foreach (var (sent, minutes) in submissions.Zip([10, 20, 70, 80, 90])) sent.Date = start.AddMinutes(minutes + 0.5);
            await context.SaveChangesAsync();
        }
        await Move(-2, -1 / 60.0);
        await Submit("bob", "SUM1", 100); // practice, too late for the ranking

        var ranking = (await As<CompetitionsController>(null).GetRanking(_id)).Value!.ToList();
        ranking.Select(r => (r.Place, r.Username, r.Points, r.Penalty)).Should().Equal((1, "ann", 100, 80), (2, "bob", 100, 100), (3, "eve", 0, 0), (3, "zoe", 0, 0));
        ranking[0].TaskPoints.Should().BeEquivalentTo(new Dictionary<string, int> { ["SUM"] = 40, ["SUM1"] = 60 });

        await using var rated = NewContext();
        (await Ratings.RateNextAsync(rated)).Should().BeTrue();
        (await Ratings.RateNextAsync(rated)).Should().BeFalse("each competition counts once");
        (await As<CompetitionsController>(null).GetRanking(_id)).Value!.Select(r => r.RatingChange).Should().Equal(50, -50, null, null);
        (await new UserRepository(rated).GetMemberAsync("ann")).Ratings.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Rating = 1050, Change = 50, CompetitionName = "Winter sprint" });

        (await SeesTask(null)).Should().BeTrue();
        (await Get(null)).Tasks.Should().HaveCount(2);
        (await new TaskRepository(NewContext()).GetTasksAsync(new TaskParams())).Should().HaveCount(2);
        var solution = (await As<SolutionsController>("ann").GetSolution(1)).Value!;
        (solution.Points, solution.TestGroups!.Count, solution.ResultsDate).Should().Be((40, 2, null));
        (await Join("ann")).Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Duel_StartsOnceAndFollowsSolutions()
    {
        await using var context = NewContext();
        var ids = await context.Users.ToDictionaryAsync(u => u.UserName!, u => u.Id);
        Duels Service() => _services.CreateScope().ServiceProvider.GetRequiredService<Duels>();
        var code = (await Service().CreateAsync(ids["ann"], new NewDuelDto { Minutes = 30 }))!;
        (await Service().JoinAsync(code, ids["bob"])).Should().Contain("no task", "tasks of a competition that hasn't ended are secret");

        await Verify();
        await Move(-2, -1);
        await Submit("ann", "SUM", 100); // solved already, so the duel gets the other task
        (await Service().JoinAsync(code, ids["ann"])).Should().Contain("yourself");
        (await Service().GetAsync(code, ids["eve"]))!.State.Should().Be("Waiting");
        var answers = await Task.WhenAll(Service().JoinAsync(code, ids["bob"]), Service().JoinAsync(code, ids["eve"]));
        answers.Count(problem => problem is null).Should().Be(1);
        var guest = answers[0] is null ? "bob" : "eve";
        (await Service().GetAsync(code, ids[guest == "bob" ? "eve" : "bob"])).Should().BeNull();

        await Submit("ann", "SUM1", 0);
        var duel = (await Service().GetAsync(code, ids["ann"]))!;
        duel.Should().BeEquivalentTo(new { State = "Running", TaskTag = "SUM1", Tests = 1, Winner = (string?)null });
        duel.Players.Select(p => (p.Username, p.Submissions, p.Points)).Should().Equal(("ann", 1, 0), (guest, 0, 0));
        await Submit(guest, "SUM1", 100);
        (await Service().GetAsync(code, ids["ann"])).Should().BeEquivalentTo(new { State = "Finished", Winner = guest });
        (await Service().GetRecentAsync(ids[guest])).Should().ContainSingle();
    }

    [Fact]
    public void DuelResult_WaitsForEarlierSolutions()
    {
        const int ann = 1, bob = 2;
        Duels.Attempt Sent(int id, int author, int points, string status = "Partially accepted") => new(id, author, status, points, 0);

        Duels.Result([Sent(1, ann, 0, Solution.Pending), Sent(2, bob, 100, "Accepted")], false).Should().Be((false, (int?)null));
        Duels.Result([Sent(1, ann, 100, "Accepted"), Sent(2, bob, 100, "Accepted")], false).Should().Be((true, (int?)ann));
        Duels.Result([Sent(1, ann, 40), Sent(2, bob, 60)], false).Should().Be((false, (int?)null));
        Duels.Result([Sent(1, ann, 40), Sent(2, bob, 60), Sent(3, ann, 60)], true).Should().Be((true, (int?)bob));
        Duels.Result([Sent(1, ann, 40), Sent(2, bob, 0, Solution.Pending)], true).Should().Be((false, (int?)null));
        Duels.Result([Sent(1, ann, 0)], true).Should().Be((true, (int?)null));
    }

    [Fact]
    public void RatingChanges_RewardBeatingStrongerPlayers()
    {
        Ratings.Changes([(1, 1000), (2, 1400)]).Should().Equal(91, -91);
        Ratings.Changes([(1, 1400), (2, 1000)]).Should().Equal(9, -9);
        Ratings.Changes([(1, 1000), (1, 1000), (3, 1000)]).Should().Equal(25, 25, -50);
        Ratings.Changes([(1, 1000)]).Should().Equal(0);
    }

    [Fact]
    public async Task CompetitionTasks_AreVerifiedOnlyWithTheCompetition()
    {
        await using var context = NewContext();
        (await new TaskRepository(context).GetTasksToVerifyAsync(new ElementParams())).Should().BeEmpty();
        (await As<ModeratorController>("mod").VerifyTask("SUM")).Should().BeOfType<NotFoundObjectResult>();
        (await As<ModeratorController>("mod").GetCompetitionToVerify(_id)).Value!.Tasks!.First().ExampleTestGroup.Should().NotBeNull();
        await Verify();
        (await context.Tasks.AllAsync(t => t.Verified)).Should().BeTrue();
    }

    [Fact]
    public async Task SentBackCompetition_WaitsForItsOrganizer()
    {
        (await AsModerator<ModeratorController>().SendCompetitionBack(_id, new ReviewDto { Comment = "Too easy" })).Should().BeOfType<NoContentResult>();
        (await AsModerator<ModeratorController>().VerifyCompetition(_id)).Should().BeOfType<NotFoundObjectResult>();
        (await As<CompetitionsController>("organizer").GetOwnCompetitions()).Value.Should().ContainSingle().Which.ReviewComment.Should().Be("Too easy");
        (await As<CompetitionsController>("ann").GetCompetitionToEdit(_id)).Result.Should().BeOfType<NotFoundObjectResult>();
        (await As<TasksController>("organizer").GetTaskToEdit("SUM")).Result.Should().BeOfType<NotFoundObjectResult>("it is edited with its competition");

        var dto = (await As<CompetitionsController>("organizer").GetCompetitionToEdit(_id)).Value!;
        dto.Tasks!.Select(t => t.Name).Should().Equal("Sum it", "Summary");
        dto.Tasks![0].TestGroups!.Should().HaveCount(2);
        dto.Tasks = [dto.Tasks[1], NewTask("Maximum"), NewTask("Third")];
        (await As<CompetitionsController>("ann").EditCompetition(_id, dto)).Should().BeOfType<NotFoundObjectResult>();
        (await As<CompetitionsController>("organizer").EditCompetition(_id, dto)).Should().BeOfType<NoContentResult>();
        dto.Tasks.RemoveAt(1);
        (await As<CompetitionsController>("organizer").EditCompetition(_id, dto)).Should().BeOfType<NoContentResult>();

        await using var context = NewContext();
        (await context.Tasks.OrderBy(t => t.Id).Select(t => t.Name).ToListAsync()).Should().Equal("Summary", "Third");
        (await context.Set<Test>().CountAsync()).Should().Be(4, "old tests are deleted");

        await Verify();
        (await As<CompetitionsController>("organizer").EditCompetition(_id, dto)).Should().BeOfType<NotFoundObjectResult>("only moderators change what they verified");
        (await AsModerator<CompetitionsController>().EditCompetition(_id, dto)).Should().BeOfType<NoContentResult>();
        await Move(-1, 1);
        (await AsModerator<CompetitionsController>().EditCompetition(_id, dto)).Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task SentBackTask_ReturnsToTheQueueOnceEdited()
    {
        await As<TasksController>("ann").AddTask(NewTask("Own task"));
        (await AsModerator<ModeratorController>().SendTaskBack("OWN", new ReviewDto { Comment = "Typo" })).Should().BeOfType<NoContentResult>();
        await using var context = NewContext();
        var repository = new TaskRepository(context);
        (await repository.GetTasksToVerifyAsync(new ElementParams())).Should().BeEmpty();
        (await repository.GetOwnTasksAsync("ann")).Should().ContainSingle().Which.ReviewComment.Should().Be("Typo");

        var dto = (await As<TasksController>("ann").GetTaskToEdit("OWN")).Value!;
        dto.Content = "Better";
        (await As<TasksController>("bob").EditTask("OWN", dto)).Should().BeOfType<NotFoundObjectResult>();
        (await As<TasksController>("ann").EditTask("OWN", dto)).Should().BeOfType<NoContentResult>();
        (await repository.GetTasksToVerifyAsync(new ElementParams())).Should().ContainSingle();

        (await AsModerator<ModeratorController>().VerifyTask("OWN")).Should().BeOfType<NoContentResult>();
        (await As<TasksController>("ann").GetTaskToEdit("OWN")).Result.Should().BeOfType<NotFoundObjectResult>();
        (await AsModerator<TasksController>().EditTask("OWN", dto)).Should().BeOfType<NoContentResult>();
        (await SeesTask("bob")).Should().BeFalse();
        (await As<TasksController>("bob").GetTask("OWN")).Value!.Content.Should().Be("Better");
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(2, 1)]
    public void Dates_AreValidated(int startsIn, int endsIn) =>
        new NewCompetitionDto { StartDate = DateTime.UtcNow.AddHours(startsIn), EndDate = DateTime.UtcNow.AddHours(endsIn) }
            .Validate(new ValidationContext(new object())).Should().ContainSingle();
}

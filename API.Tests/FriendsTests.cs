using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using API.Controllers;
using API.Data;
using API.DTOs;
using API.Entities;
using API.Services;
using API.SignalR;
using FakeItEasy;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace API.Tests;

/// <summary>Friends and duels between them, with the real controllers and database.</summary>
public sealed class FriendsTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly IHubContext<PresenceHub> _hub = A.Fake<IHubContext<PresenceHub>>();
    private ServiceProvider _services = null!;
    private Dictionary<string, int> _ids = null!;

    public async Task InitializeAsync()
    {
        _connection.Open();
        _services = new ServiceCollection().AddDbContext<DataContext>(o => o.UseSqlite(_connection)).AddSingleton(_hub)
            .AddScoped<Duels>().AddScoped<Friends>().BuildServiceProvider();
        await using var context = NewContext();
        await context.Database.MigrateAsync();
        context.AddRange(new[] { "ann", "bob", "eve", "zoe" }.Select(name => new AppUser { UserName = name, NormalizedUserName = name.ToUpper() }));
        await context.SaveChangesAsync();
        _ids = await context.Users.ToDictionaryAsync(u => u.UserName!, u => u.Id);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private DataContext NewContext() => _services.CreateScope().ServiceProvider.GetRequiredService<DataContext>();

    private T SignIn<T>(T controller, string username) where T : ControllerBase
    {
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, username), new Claim(ClaimTypes.NameIdentifier, _ids[username].ToString())]);
        controller.ControllerContext = new() { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } };
        return controller;
    }

    private FriendsController FriendsOf(string username)
    {
        var services = _services.CreateScope().ServiceProvider;
        return SignIn(new FriendsController(services.GetRequiredService<Friends>(), new UnitOfWork(services.GetRequiredService<DataContext>())), username);
    }

    private DuelsController DuelsOf(string username) => SignIn(new DuelsController(_services.CreateScope().ServiceProvider.GetRequiredService<Duels>()), username);

    /// <summary>Friends / incoming / sent</summary>
    private async Task<string> Seen(string username)
    {
        var dto = (await FriendsOf(username).Get()).Value!;
        return $"{string.Join(",", dto.Friends.Select(f => f.Username))}/{string.Join(",", dto.Incoming)}/{string.Join(",", dto.Sent)}";
    }

    private async Task Befriend(string one, string other)
    {
        await FriendsOf(one).Add(other);
        await FriendsOf(other).Add(one);
    }

    private async Task<string?> Invite(string host, string friend) =>
        (await DuelsOf(host).Create(new NewDuelDto { Minutes = 30, Friend = friend })).Value?.Code;

    [Fact]
    public async Task Request_IsAcceptedByAskingBack()
    {
        (await FriendsOf("ann").Add("bob")).Should().BeOfType<NoContentResult>();
        (await Seen("ann"), await Seen("bob"), await Seen("eve")).Should().Be(("//bob", "/ann/", "//"));
        A.CallTo(() => _hub.Clients.Users(A<IReadOnlyList<string>>.That.Contains(_ids["bob"].ToString()))).MustHaveHappenedOnceExactly();

        await FriendsOf("ann").Add("bob"); // again, which accepts nothing
        (await Seen("bob")).Should().Be("/ann/");

        await FriendsOf("bob").Add("ann");
        (await Seen("ann"), await Seen("bob")).Should().Be(("bob//", "ann//"));
    }

    [Theory]
    [InlineData("ann")] // takes it back
    [InlineData("bob")] // declines
    public async Task Request_CanBeRemovedByBoth(string who)
    {
        await FriendsOf("ann").Add("bob");
        await FriendsOf(who).Remove(who == "ann" ? "bob" : "ann");
        (await Seen("ann"), await Seen("bob")).Should().Be(("//", "//"));
    }

    [Fact]
    public async Task Unfriending_RemovesBothSidesAndNobodyElse()
    {
        await Befriend("ann", "bob");
        await Befriend("ann", "eve");
        await FriendsOf("bob").Remove("ann");
        (await Seen("ann"), await Seen("bob"), await Seen("eve")).Should().Be(("eve//", "//", "ann//"));
    }

    [Fact]
    public async Task Yourself_AndUnknownPeople_AreRefused()
    {
        (await FriendsOf("ann").Add("ann")).Should().BeOfType<BadRequestObjectResult>();
        (await FriendsOf("ann").Add("nobody")).Should().BeOfType<NotFoundObjectResult>();
        (await FriendsOf("ann").Remove("nobody")).Should().BeOfType<NotFoundObjectResult>();
        (await Seen("ann")).Should().Be("//");
    }

    [Fact]
    public async Task DeletedAccount_LeavesNoFriendsOrInvitations()
    {
        await Befriend("ann", "bob");
        await FriendsOf("bob").Add("eve");
        var code = await Invite("ann", "bob");
        await using var context = NewContext();
        await context.Users.Where(u => u.UserName == "bob").ExecuteDeleteAsync();

        (await Seen("ann"), await Seen("eve")).Should().Be(("//", "//"));
        (await context.Duels.AnyAsync(d => d.Code == code)).Should().BeFalse("it mustn't turn into a duel for anybody");
    }

    [Fact]
    public async Task Friends_ShowRatingAndDifferentTasksWithoutSecretResults()
    {
        await Befriend("ann", "bob");
        await using var context = NewContext();
        AlgTask NewTask(string tag) => new() { NameTag = tag, AuthorId = _ids["zoe"], Verified = true };
        Competition NewCompetition(int endsInHours) => new() { OrganizerId = _ids["zoe"], EndDate = System.DateTime.UtcNow.AddHours(endsInHours) };
        var (once, secret, ended, running) = (NewTask("AAA"), NewTask("BBB"), NewCompetition(-1), NewCompetition(1));
        Solution Solve(AlgTask task, Competition? competition = null, int points = 100) => new() { Task = task, Competition = competition, Points = points, AuthorId = _ids["bob"] };
        context.AddRange(Solve(once), Solve(once, ended), Solve(secret, running), Solve(NewTask("CCC"), points: 50));
        context.Add(new RatingChange { UserId = _ids["bob"], Competition = ended, Rating = 1040 });
        await context.SaveChangesAsync();

        (await FriendsOf("ann").Get()).Value!.Friends.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Username = "bob", Rating = 1040, Solved = 1 });
        (await FriendsOf("bob").Get()).Value!.Friends.Single().Rating.Should().BeNull();
    }

    [Fact]
    public async Task Invitation_IsOnlyForThatFriend()
    {
        await FriendsOf("ann").Add("bob");
        (await Invite("ann", "bob")).Should().BeNull("a request isn't a friendship yet");
        await FriendsOf("bob").Add("ann");

        await Invite("ann", "bob");
        var code = (await Invite("ann", "bob"))!;
        (await FriendsOf("bob").Get()).Value!.Duels.Should().ContainSingle("a new invitation replaces the old one")
            .Which.Should().BeEquivalentTo(new { Code = code, Username = "ann", Minutes = 30 });
        (await DuelsOf("ann").Get(code)).Value.Should().BeEquivalentTo(new { State = "Waiting", Invited = "bob" });

        (await DuelsOf("eve").Get(code)).Result.Should().BeOfType<BadRequestObjectResult>();
        (await DuelsOf("eve").Join(code)).Should().BeOfType<BadRequestObjectResult>();
        (await DuelsOf("eve").Cancel(code)).Should().BeOfType<BadRequestObjectResult>();

        await using var context = NewContext();
        context.Add(new AlgTask { NameTag = "SUM", Name = "Sum", AuthorId = _ids["zoe"], Verified = true });
        await context.SaveChangesAsync();
        (await DuelsOf("bob").Join(code)).Should().BeOfType<NoContentResult>();
        (await FriendsOf("bob").Get()).Value!.Duels.Should().BeEmpty();
        (await DuelsOf("ann").Get(code)).Value!.State.Should().Be("Running");
        (await DuelsOf("bob").Cancel(code)).Should().BeOfType<BadRequestObjectResult>("it has started");
    }

    [Theory]
    [InlineData("ann")]
    [InlineData("bob")]
    public async Task Invitation_CanBeCancelledOrDeclined(string who)
    {
        await Befriend("ann", "bob");
        var code = (await Invite("ann", "bob"))!;
        (await DuelsOf(who).Cancel(code)).Should().BeOfType<NoContentResult>();
        (await FriendsOf("bob").Get()).Value!.Duels.Should().BeEmpty();
        (await DuelsOf("bob").Join(code)).Should().BeOfType<BadRequestObjectResult>();
    }
}

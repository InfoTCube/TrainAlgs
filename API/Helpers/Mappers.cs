using System.Globalization;
using System.Linq.Expressions;
using API.DTOs;
using API.Entities;

namespace API.Helpers;

/// <summary>To* methods map loaded objects. Expressions run inside the SQL query, so they load only what the DTO needs.</summary>
public static class Mappers
{
    public static readonly Expression<Func<AlgTask, ListedTaskDto>> ListedTask = task => new ListedTaskDto
    {
        Name = task.Name,
        NameTag = task.NameTag,
        AuthorUsername = task.Author!.UserName,
        Tags = task.Tags,
        TimeLimit = task.TimeLimit,
        MemoryLimit = task.MemoryLimit,
        Submissions = task.Solutions!.Count,
        AverageResult = task.Solutions.Any() ? (short)(task.Solutions.Sum(s => s.Points) / task.Solutions.Count) : (short)0,
        CorrectPercent = task.Solutions.Any() ? (short)(task.Solutions.Count(s => s.Points == 100) * 100 / task.Solutions.Count) : (short)0,
        Rating = task.Ratings!.Count < 3 ? 0 : task.Ratings.Average(r => (double)r.Rate)
    };

    /// <summary>Results of a competition stay secret until it ends. Everything that shows or counts points has to ask this.</summary>
    public static Expression<Func<Solution, bool>> ResultsArePublic(DateTime now) =>
        solution => solution.Competition == null || solution.Competition.EndDate <= now;

    public static Expression<Func<Solution, ListedSolutionDto>> ListedSolution(DateTime now) => solution => new ListedSolutionDto
    {
        Id = solution.Id,
        Language = solution.Language,
        Status = solution.Competition == null || solution.Competition.EndDate <= now || solution.Status == Solution.Pending || solution.Status == Solution.CompilationError ? solution.Status
            : solution.TestGroups!.Any(g => g.Number == 0 && g.Tests!.Any(t => t.Status != "Ok")) ? Solution.ExamplesFailed : Solution.ExamplesPassed,
        Points = solution.Competition == null || solution.Competition.EndDate <= now ? solution.Points : null,
        AlgTaskTag = solution.Task!.NameTag,
        AlgTaskName = solution.Task.Name,
        AuthorUsername = solution.Author!.UserName,
        Date = solution.Date
    };

    public static readonly Expression<Func<AppUser, SearchedMemberDto>> SearchedMember = user => new SearchedMemberDto
    {
        Username = user.UserName,
        Created = user.Created,
        LastActive = user.LastActive,
        Country = user.Country,
        isModerator = user.UserRoles!.Any(ur => ur.Role!.Name == "Moderator"),
        isAdmin = user.UserRoles!.Any(ur => ur.Role!.Name == "Admin")
    };

    public static readonly Expression<Func<Competition, ListedCompetitionDto>> ListedCompetition = competition => new ListedCompetitionDto
    {
        Id = competition.Id,
        Name = competition.Name,
        StartDate = competition.StartDate,
        EndDate = competition.EndDate
    };

    public static AppUser ToEntity(this RegisterDto dto) => new()
    {
        UserName = dto.Username!.ToLower(),
        FirstName = dto.FirstName,
        LastName = dto.LastName,
        Email = dto.Email,
        Country = dto.Country
    };

    public static AlgTask ToEntity(this NewTaskDto dto)
    {
        var task = new AlgTask();
        dto.CopyTo(task);
        return task;
    }

    public static Competition ToEntity(this NewCompetitionDto dto)
    {
        var competition = new Competition { Tasks = dto.Tasks!.Select(ToEntity).ToList() };
        dto.CopyTo(competition);
        return competition;
    }

    /// <summary>Tests are replaced, so an existing task needs them loaded.</summary>
    public static void CopyTo(this NewTaskDto dto, AlgTask task)
    {
        task.Name = dto.Name;
        task.Content = dto.Content;
        task.Tags = dto.Tags!.Distinct().ToList();
        task.TimeLimit = dto.TimeLimit;
        task.MemoryLimit = dto.MemoryLimit;
        task.TestGroups = dto.TestGroups!.Select(group => new TestGroup
        {
            Number = group.Number,
            Points = group.Points,
            Tests = group.Tests!.Select(test => new Test { Number = test.Number, Input = test.Input, Output = test.Output }).ToList()
        }).ToList();
    }

    /// <summary>Everything but the tasks.</summary>
    public static void CopyTo(this NewCompetitionDto dto, Competition competition)
    {
        competition.Name = dto.Name;
        competition.Description = dto.Description;
        competition.SubmissionsLimit = dto.SubmissionsLimit;
        competition.StartDate = dto.StartDate;
        competition.EndDate = dto.EndDate;
    }

    /// <summary>Everything about a task, secret tests too: only for its author and moderators.</summary>
    public static NewTaskDto ToEditDto(this AlgTask task) => new()
    {
        Name = task.Name,
        Content = task.Content,
        Tags = task.Tags,
        TimeLimit = task.TimeLimit,
        MemoryLimit = task.MemoryLimit,
        TestGroups = task.TestGroups!.OrderBy(group => group.Number).Select(group => new NewTestGroupDto
        {
            Number = group.Number,
            Points = group.Points,
            Tests = group.Tests!.OrderBy(test => test.Number).Select(test => new NewTestDto { Number = test.Number, Input = test.Input, Output = test.Output }).ToList()
        }).ToList()
    };

    public static NewCompetitionDto ToEditDto(this Competition competition) => new()
    {
        Name = competition.Name,
        Description = competition.Description,
        SubmissionsLimit = competition.SubmissionsLimit,
        StartDate = competition.StartDate,
        EndDate = competition.EndDate,
        Tasks = competition.Tasks!.OrderBy(task => task.Id).Select(ToEditDto).ToList()
    };

    // The same rule as in ListedSolution, which has to be a single expression
    private static string? VisibleStatus(Solution solution)
    {
        if (solution.Competition is not { HasEnded: false } || solution.Status is Solution.Pending or Solution.CompilationError) return solution.Status;
        var failed = (solution.TestGroups ?? []).Any(g => g.Number == 0 && g.Tests!.Any(t => t.Status != "Ok"));
        return failed ? Solution.ExamplesFailed : Solution.ExamplesPassed;
    }

    public static TaskDto ToDto(this AlgTask task) => new()
    {
        Name = task.Name,
        NameTag = task.NameTag,
        Content = task.Content,
        Tags = task.Competition is { HasEnded: false } ? [] : task.Tags,
        TimeLimit = task.TimeLimit,
        MemoryLimit = task.MemoryLimit,
        AuthorUsername = task.Author?.UserName,
        ExampleTestGroup = task.TestGroups?.FirstOrDefault(group => group.Number == 0)?.ToDto()
    };

    private static TestGroupDto ToDto(this TestGroup group) => new()
    {
        Number = group.Number,
        Points = group.Points,
        Tests = (group.Tests ?? []).Select(test => new TestDto { Number = test.Number, Input = test.Input, Output = test.Output }).ToList()
    };

    public static CompetitionDto ToDto(this Competition competition) => new()
    {
        Id = competition.Id,
        Name = competition.Name,
        Description = competition.Description,
        Tasks = (competition.Tasks ?? []).Select(ToDto).ToList(),
        SubmissionsLimit = competition.SubmissionsLimit,
        StartDate = competition.StartDate,
        EndDate = competition.EndDate,
        OrganizerUsername = competition.Organizer?.UserName
    };

    public static SolutionDto ToDto(this Solution solution) => new()
    {
        Id = solution.Id,
        Code = solution.Code,
        Language = solution.Language,
        Status = VisibleStatus(solution),
        ErrorMessage = solution.ErrorMessage,
        Points = solution.Competition is { HasEnded: false } ? null : solution.Points,
        ResultsDate = solution.Competition is { HasEnded: false } running ? running.EndDate : null,
        AlgTaskTag = solution.Task?.NameTag,
        AlgTaskName = solution.Task?.Name,
        AuthorUsername = solution.Author?.UserName,
        Date = solution.Date,
        TestGroups = (solution.TestGroups ?? []).Where(group => group.Number == 0 || solution.Competition is not { HasEnded: false }).Select(group => new TestGroupSolutionDto
        {
            Number = group.Number,
            Points = group.Points,
            MaxPoints = solution.Task?.TestGroups?.FirstOrDefault(g => g.Number == group.Number)?.Points ?? 0,
            Tests = (group.Tests ?? []).Select(test => new TestSolutionDto
            {
                Number = test.Number,
                Time = test.Time,
                Memory = test.Memory,
                TimeLimit = solution.Task?.TimeLimit ?? 0,
                MemoryLimit = solution.Task?.MemoryLimit ?? 0,
                Status = test.Status,
                Error = test.Error
            }).ToList()
        }).ToList()
    };

    public static JudgeJobDto ToJudgeJob(this Solution solution) => new()
    {
        SolutionId = solution.Id,
        Language = solution.Language,
        Code = solution.Code,
        TimeLimit = solution.Task!.TimeLimit,
        MemoryLimit = solution.Task.MemoryLimit,
        TestGroups = solution.Task.TestGroups!.Select(ToDto).ToList()
    };

    public static List<TestGroupSolution> ToEntities(this IEnumerable<TestGroupSolutionDto> groups) => groups.Select(group => new TestGroupSolution
    {
        Number = group.Number,
        Points = group.Points,
        Tests = (group.Tests ?? []).Select(test => new TestSolution
        {
            Number = test.Number,
            Time = test.Time,
            Memory = test.Memory,
            Status = test.Status,
            Error = test.Error
        }).ToList()
    }).ToList();

    /// <param name="solved">When each solved task was solved for the first time.</param>
    public static GraphChartDto ToGraphChart(IEnumerable<DateTime> solved, DateTime today)
    {
        var perDay = solved.GroupBy(date => date.Date).OrderByDescending(day => day.Key).ToList();
        var lastYear = perDay.Where(day => day.Key > today.Date.AddDays(-365)).ToList();
        var lastMonth = perDay.Where(day => day.Key > today.Date.AddDays(-30)).ToList();

        return new GraphChartDto
        {
            // The client looks days up by exactly this format, so it must not depend on the server's culture.
            Solutions = perDay.Select(day => Tuple.Create(day.Key.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture), day.Count())).ToList(),
            SolvedAllTime = perDay.Sum(day => day.Count()),
            SolvedLastYear = lastYear.Sum(day => day.Count()),
            SolvedLastMonth = lastMonth.Sum(day => day.Count()),
            SolvedInRowAllTime = LongestStreak(perDay.Select(day => day.Key)),
            SolvedInRowLastYear = LongestStreak(lastYear.Select(day => day.Key)),
            SolvedInRowLastMonth = LongestStreak(lastMonth.Select(day => day.Key))
        };
    }

    private static int LongestStreak(IEnumerable<DateTime> daysDescending)
    {
        int longest = 0, current = 0;
        DateTime? previous = null;
        foreach (var day in daysDescending)
        {
            current = previous == day.AddDays(1) ? current + 1 : 1;
            longest = Math.Max(longest, current);
            previous = day;
        }
        return longest;
    }
}

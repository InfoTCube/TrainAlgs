using API.DTOs;
using API.Entities;
using API.Helpers;

namespace API.Interfaces;

public interface ICompetitionRepository
{
    Task AddCompetitionAsync(Competition competition);
    Task<Competition> GetCompetitionByIdAsync(int id);
    Task<Competition> GetCompetitionToVerifyByIdAsync(int id);
    /// <summary>Any competition with all tests, whatever its state. Check who asks.</summary>
    Task<Competition> GetCompetitionToEditAsync(int id);
    Task<List<OwnItemDto>> GetOwnCompetitionsAsync(string username);
    Task<PagedList<ListedCompetitionDto>> GetCompetitionsAsync(ElementParams compParams);
    Task<PagedList<ListedCompetitionDto>> GetCompetitionsToVerifyAsync(ElementParams elementParams);
    Task<int> CountParticipantsAsync(int id);
    Task<bool> HasJoinedAsync(int id, string username);
    Task JoinAsync(int id, AppUser user);
    /// <summary>How many times the user submitted to the task during the competition.</summary>
    Task<int> CountSubmissionsAsync(int id, int taskId, string username);
    Task<List<RankingRowDto>> GetRankingAsync(int id);
}

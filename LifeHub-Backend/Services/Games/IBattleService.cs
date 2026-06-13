using LifeHub.DTOs;

namespace LifeHub.Services.Games
{
    public interface IBattleService
    {
        Task<ServiceResult<BattleSessionDto>> StartBotBattleAsync(string userId, StartBotBattleDto dto);
        Task<ServiceResult<BattleSessionDto>> ChallengePlayerAsync(string userId, ChallengePlayerDto dto);
        Task<ServiceResult<BattleSessionDto>> AcceptChallengeAsync(string userId, int battleSessionId);
        Task<ServiceResult<BattleSessionDto>> GetBattleAsync(int battleSessionId, string userId);
        Task<ServiceResult<List<BattleSessionDto>>> GetBattleHistoryAsync(string userId, int page, int pageSize);
        Task<ServiceResult<(BattleSessionDto session, bool battleEnded)>> ProcessTurnAsync(string userId, SubmitActionDto dto);
    }
}

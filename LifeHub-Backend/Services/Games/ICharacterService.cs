using LifeHub.DTOs;

namespace LifeHub.Services.Games
{
    public interface ICharacterService
    {
        Task<ServiceResult<List<GameCharacterDto>>> GetCharactersAsync(string userId);
        Task<ServiceResult<GameCharacterDto>> GetCharacterAsync(int id, string userId);
        Task<ServiceResult<GameCharacterDto>> CreateCharacterAsync(string userId, CreateCharacterDto dto);
        Task<ServiceResult<bool>> DeleteCharacterAsync(int id, string userId);
        List<CharacterTestQuestionDto> GetTestQuestions();
        Task<ServiceResult<DailyProgressDto>> GetDailyProgressAsync(int characterId, string userId);
        Task<ServiceResult<List<CharacterBattleHistoryEntryDto>>> GetCharacterHistoryAsync(int characterId, string userId);
        Task<ServiceResult<LevelUpOptionsDto>> GetLevelUpOptionsAsync(int characterId, string userId);
        Task<ServiceResult<GameCharacterDto>> ApplyLevelUpAsync(int characterId, string userId, ApplyLevelUpDto dto);
    }
}

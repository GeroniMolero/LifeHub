using System.ComponentModel.DataAnnotations;

namespace LifeHub.DTOs
{
    // ── Character ────────────────────────────────────────────────────────────

    public class GameCharacterDto
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!;
        public string Name { get; set; } = null!;
        public int Class { get; set; }
        public string ClassName { get; set; } = null!;
        public int Level { get; set; }
        public int Experience { get; set; }
        public int ExperienceToNextLevel { get; set; }
        public int PendingLevelUps { get; set; }
        public int Strength { get; set; }
        public int Intelligence { get; set; }
        public int Speed { get; set; }
        public int Vitality { get; set; }
        public int Endurance { get; set; }
        public int MaxHealth { get; set; }
        public int MaxStamina { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateCharacterDto
    {
        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = null!;

        [Required]
        [MinLength(10), MaxLength(10)]
        public int[] Answers { get; set; } = [];
    }

    // ── Battle ───────────────────────────────────────────────────────────────

    public class BattleSessionDto
    {
        public int Id { get; set; }
        public GameCharacterDto AttackerCharacter { get; set; } = null!;
        public GameCharacterDto? DefenderCharacter { get; set; }
        public bool IsBot { get; set; }
        public int BotDifficulty { get; set; }
        public int Status { get; set; }
        public int CurrentTurn { get; set; }
        public int AttackerCurrentHp { get; set; }
        public int DefenderCurrentHp { get; set; }
        public int AttackerCurrentStamina { get; set; }
        public int DefenderCurrentStamina { get; set; }
        public bool AttackerDefending { get; set; }
        public bool DefenderDefending { get; set; }
        public string CurrentActorSide { get; set; } = null!;
        public int? WinnerCharacterId { get; set; }
        public bool RewardsGranted { get; set; }
        public bool IsRanked { get; set; }
        public List<BattleTurnDto> TurnLog { get; set; } = [];
        public DateTime StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    public class BattleTurnDto
    {
        public int TurnNumber { get; set; }
        public string ActorSide { get; set; } = null!;
        public string Action { get; set; } = null!;
        public int DamageDealt { get; set; }
        public int AttackerHpAfter { get; set; }
        public int DefenderHpAfter { get; set; }
        public bool Dodged { get; set; }
        public string Description { get; set; } = null!;
    }

    public class StartBotBattleDto
    {
        [Required]
        public int CharacterId { get; set; }

        [Range(0, 2)]
        public int Difficulty { get; set; } = 1;
    }

    public class ChallengePlayerDto
    {
        [Required]
        public int AttackerCharacterId { get; set; }

        [Required]
        public int DefenderCharacterId { get; set; }
    }

    public class SubmitActionDto
    {
        [Required]
        public int BattleSessionId { get; set; }

        [Required]
        public string Action { get; set; } = null!;
    }

    public class DailyProgressDto
    {
        public int RankedBattlesPlayed { get; set; }
        public int MaxRankedBattles { get; set; }
        public bool HasRewardsAvailable { get; set; }
    }

    // ── Test / Quiz ───────────────────────────────────────────────────────────

    public class CharacterTestQuestionDto
    {
        public int Index { get; set; }
        public string Text { get; set; } = null!;
        public List<CharacterTestOptionDto> Options { get; set; } = [];
    }

    public class CharacterTestOptionDto
    {
        public int Index { get; set; }
        public string Text { get; set; } = null!;
    }

    // ── Battle History ────────────────────────────────────────────────────────

    public class CharacterBattleHistoryEntryDto
    {
        public int Id { get; set; }
        public string OpponentName { get; set; } = null!;
        public bool Won { get; set; }
        public bool IsBot { get; set; }
        public int BotDifficulty { get; set; }
        public DateTime PlayedAt { get; set; }
    }

    // ── Level-up ──────────────────────────────────────────────────────────────

    public class LevelUpOptionDto
    {
        public string StatKey { get; set; } = null!;
        public string Label { get; set; } = null!;
        public int Amount { get; set; } = 4;
    }

    public class LevelUpOptionsDto
    {
        public LevelUpOptionDto Option1 { get; set; } = null!;
        public LevelUpOptionDto Option2 { get; set; } = null!;
        public int PendingLevelUps { get; set; }
    }

    public class ApplyLevelUpDto
    {
        [Required]
        public string StatKey { get; set; } = null!;
    }
}

namespace LifeHub.Models
{
    public class BattleSession
    {
        public int Id { get; set; }

        public int AttackerCharacterId { get; set; }
        public GameCharacter AttackerCharacter { get; set; } = null!;

        public int? DefenderCharacterId { get; set; }
        public GameCharacter? DefenderCharacter { get; set; }

        public bool IsBot { get; set; }
        public BotDifficulty BotDifficulty { get; set; } = BotDifficulty.Medium;

        public BattleStatus Status { get; set; } = BattleStatus.WaitingForOpponent;
        public int CurrentTurn { get; set; } = 1;

        // HP y stamina actuales (se decrementan durante la batalla)
        public int AttackerCurrentHp { get; set; }
        public int DefenderCurrentHp { get; set; }
        public int AttackerCurrentStamina { get; set; }
        public int DefenderCurrentStamina { get; set; }

        // Flags de turno
        public bool AttackerDefending { get; set; } = false;
        public bool DefenderDefending { get; set; } = false;

        // Turno actual en PvP: "attacker" o "defender"
        public string CurrentActorSide { get; set; } = "attacker";

        public int? WinnerCharacterId { get; set; }
        public GameCharacter? WinnerCharacter { get; set; }

        public bool RewardsGranted { get; set; } = false;
        public bool IsRanked { get; set; } = true;

        public string TurnLogJson { get; set; } = "[]";

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }
    }

    public enum BattleStatus
    {
        WaitingForOpponent = 0,
        InProgress         = 1,
        Completed          = 2,
        Abandoned          = 3
    }

    public enum BotDifficulty
    {
        Easy   = 0,
        Medium = 1,
        Hard   = 2
    }
}

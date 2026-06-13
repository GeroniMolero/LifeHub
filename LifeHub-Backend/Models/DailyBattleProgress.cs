namespace LifeHub.Models
{
    public class DailyBattleProgress
    {
        public int Id { get; set; }
        public int CharacterId { get; set; }
        public DateOnly Date { get; set; }
        public int RankedBattlesPlayed { get; set; } = 0;
        public int MaxRankedBattles { get; set; } = 5;

        public GameCharacter Character { get; set; } = null!;

        public bool HasRewardsAvailable => RankedBattlesPlayed < MaxRankedBattles;
    }
}

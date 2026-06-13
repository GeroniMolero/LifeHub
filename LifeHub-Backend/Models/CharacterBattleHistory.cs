namespace LifeHub.Models
{
    public class CharacterBattleHistory
    {
        public int Id { get; set; }
        public int CharacterId { get; set; }
        public string OpponentName { get; set; } = null!;
        public bool Won { get; set; }
        public bool IsBot { get; set; }
        public int BotDifficulty { get; set; }
        public DateTime PlayedAt { get; set; } = DateTime.UtcNow;

        public GameCharacter Character { get; set; } = null!;
    }
}

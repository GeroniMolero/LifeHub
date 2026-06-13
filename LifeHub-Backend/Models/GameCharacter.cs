namespace LifeHub.Models
{
    public class GameCharacter
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!;
        public string Name { get; set; } = null!;
        public CharacterClass Class { get; set; }
        public int Level { get; set; } = 1;
        public int Experience { get; set; } = 0;
        public int PendingLevelUps { get; set; } = 0;

        public int Strength { get; set; }
        public int Intelligence { get; set; }
        public int Speed { get; set; }
        public int Vitality { get; set; }
        public int Endurance { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ApplicationUser User { get; set; } = null!;

        public int MaxHealth => 50 + Vitality * 10;
        public int MaxStamina => 20 + Endurance * 5 + Intelligence * 2;
        public int ExperienceToNextLevel => Level * 100;
    }

    public enum CharacterClass
    {
        Warrior = 0,
        Mage    = 1,
        Rogue   = 2,
        Tank    = 3,
        Monk    = 4
    }
}

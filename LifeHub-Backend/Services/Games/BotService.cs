using LifeHub.Models;

namespace LifeHub.Services.Games
{
    public static class BotService
    {
        private static readonly Random _rng = new();

        public static string DecideAction(BattleSession session, bool botIsAttacker, GameCharacter? botChar = null)
        {
            var botHp      = botIsAttacker ? session.AttackerCurrentHp      : session.DefenderCurrentHp;
            var botStamina = botIsAttacker ? session.AttackerCurrentStamina : session.DefenderCurrentStamina;
            botChar      ??= botIsAttacker ? session.AttackerCharacter      : session.DefenderCharacter!;
            var botMaxHp   = botChar.MaxHealth;

            return session.BotDifficulty switch
            {
                BotDifficulty.Easy   => DecideEasy(botStamina),
                BotDifficulty.Medium => DecidetMedium(botHp, botMaxHp, botStamina),
                BotDifficulty.Hard   => DecideHard(botHp, botMaxHp, botStamina),
                _                    => "BasicAttack"
            };
        }

        private static string DecideEasy(int stamina)
        {
            // Bot fácil: siempre ataque básico, ocasionalmente se defiende
            return _rng.Next(100) < 15 ? "Defend" : "BasicAttack";
        }

        private static string DecidetMedium(int hp, int maxHp, int stamina)
        {
            double hpPct = (double)hp / maxHp;

            if (hpPct < 0.25 && stamina >= 20)
                return "PowerAttack"; // desesperado

            if (hpPct < 0.4)
                return _rng.Next(100) < 40 ? "Defend" : "BasicAttack";

            if (stamina >= 30 && _rng.Next(100) < 25)
                return "SpecialSkill";

            if (stamina >= 20 && _rng.Next(100) < 30)
                return "PowerAttack";

            return _rng.Next(100) < 15 ? "Defend" : "BasicAttack";
        }

        private static string DecideHard(int hp, int maxHp, int stamina)
        {
            double hpPct = (double)hp / maxHp;

            // Con poca vida: ataque fuerte o defensa
            if (hpPct < 0.3)
                return stamina >= 30 ? "SpecialSkill" : (stamina >= 20 ? "PowerAttack" : "Defend");

            // Con mucha stamina: habilidad especial
            if (stamina >= 30 && _rng.Next(100) < 40)
                return "SpecialSkill";

            if (stamina >= 20 && _rng.Next(100) < 40)
                return "PowerAttack";

            // Defensa táctica
            if (_rng.Next(100) < 20)
                return "Defend";

            return "BasicAttack";
        }

        /// <summary>Genera un personaje bot con stats escalados al nivel del oponente.</summary>
        public static (int str, int intel, int spd, int vit, int end) GenerateBotStats(int playerLevel, BotDifficulty difficulty)
        {
            double mult = difficulty switch
            {
                BotDifficulty.Easy   => 0.75,
                BotDifficulty.Medium => 1.0,
                BotDifficulty.Hard   => 1.25,
                _                    => 1.0
            };

            int basePool = 5 + (playerLevel - 1) * 2;
            int pool     = (int)(basePool * mult);

            // Distribución equilibrada con variación aleatoria
            int str   = pool + _rng.Next(-2, 3);
            int intel = pool + _rng.Next(-2, 3);
            int spd   = pool + _rng.Next(-2, 3);
            int vit   = pool + _rng.Next(-2, 3);
            int end   = pool + _rng.Next(-2, 3);

            return (Math.Max(3, str), Math.Max(3, intel), Math.Max(3, spd), Math.Max(3, vit), Math.Max(3, end));
        }
    }
}

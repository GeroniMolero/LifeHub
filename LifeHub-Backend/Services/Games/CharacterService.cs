using LifeHub.Data;
using LifeHub.DTOs;
using LifeHub.Models;
using Microsoft.EntityFrameworkCore;

namespace LifeHub.Services.Games
{
    public class CharacterService : ICharacterService
    {
        private readonly ApplicationDbContext _context;

        public CharacterService(ApplicationDbContext context)
        {
            _context = context;
        }

        // ── Test questions ───────────────────────────────────────────────────

        public List<CharacterTestQuestionDto> GetTestQuestions() => TestQuestions;

        private static readonly List<CharacterTestQuestionDto> TestQuestions =
        [
            new() {
                Index = 0,
                Text = "Ante un enemigo desconocido, tu primera reacción es...",
                Options = [
                    new() { Index = 0, Text = "Atacar con toda tu fuerza antes de que reaccione" },
                    new() { Index = 1, Text = "Observarle y analizar sus puntos débiles" },
                    new() { Index = 2, Text = "Rodearle en busca del ángulo perfecto" },
                    new() { Index = 3, Text = "Ponerte en posición defensiva" },
                ]
            },
            new() {
                Index = 1,
                Text = "Tu arma favorita sería...",
                Options = [
                    new() { Index = 0, Text = "Una espada de dos manos" },
                    new() { Index = 1, Text = "Un bastón o libro de hechizos" },
                    new() { Index = 2, Text = "Dagas o espadas cortas" },
                    new() { Index = 3, Text = "Escudo y espada" },
                ]
            },
            new() {
                Index = 2,
                Text = "¿Cuál es tu punto fuerte en una batalla larga?",
                Options = [
                    new() { Index = 0, Text = "No me canso fácilmente" },
                    new() { Index = 1, Text = "Resisto más golpes que nadie" },
                    new() { Index = 2, Text = "Nunca fallo un golpe" },
                    new() { Index = 3, Text = "Siempre tengo energía para otro hechizo" },
                ]
            },
            new() {
                Index = 3,
                Text = "Ante una misión peligrosa, piensas...",
                Options = [
                    new() { Index = 0, Text = "Yo voy delante, los demás que cubran" },
                    new() { Index = 1, Text = "Necesito prepararme bien antes de entrar" },
                    new() { Index = 2, Text = "Entro y salgo rápido sin que me vean" },
                    new() { Index = 3, Text = "Esperamos a que ellos ataquen primero" },
                ]
            },
            new() {
                Index = 4,
                Text = "Tu mayor fortaleza como combatiente es...",
                Options = [
                    new() { Index = 0, Text = "La fuerza bruta" },
                    new() { Index = 1, Text = "La sabiduría táctica" },
                    new() { Index = 2, Text = "La velocidad y agilidad" },
                    new() { Index = 3, Text = "La resistencia inquebrantable" },
                ]
            },
            new() {
                Index = 5,
                Text = "En tu tiempo libre, te encuentras...",
                Options = [
                    new() { Index = 0, Text = "Entrenando combate físico" },
                    new() { Index = 1, Text = "Leyendo y estudiando nuevas técnicas" },
                    new() { Index = 2, Text = "Practicando acrobacias o corriendo" },
                    new() { Index = 3, Text = "Meditando y recuperando energías" },
                ]
            },
            new() {
                Index = 6,
                Text = "Si tu compañero cae herido, tú...",
                Options = [
                    new() { Index = 0, Text = "Liquidas al enemigo antes de que siga atacando" },
                    new() { Index = 1, Text = "Usas tus conocimientos para curarle" },
                    new() { Index = 2, Text = "Distraes rápidamente a los enemigos" },
                    new() { Index = 3, Text = "Le cubres aguantando todos los golpes" },
                ]
            },
            new() {
                Index = 7,
                Text = "Tu tipo de victoria ideal es...",
                Options = [
                    new() { Index = 0, Text = "Un golpe devastador que acaba con todo" },
                    new() { Index = 1, Text = "Una victoria calculada paso a paso" },
                    new() { Index = 2, Text = "Desgastar al enemigo con movimientos rápidos" },
                    new() { Index = 3, Text = "Sobrevivir hasta que el enemigo cometa un error" },
                ]
            },
            new() {
                Index = 8,
                Text = "¿Qué te daría más miedo en combate?",
                Options = [
                    new() { Index = 0, Text = "Quedarme sin energía para atacar" },
                    new() { Index = 1, Text = "Que me superen en velocidad" },
                    new() { Index = 2, Text = "Que aguanten más golpes que yo" },
                    new() { Index = 3, Text = "Que sean más listos que yo" },
                ]
            },
            new() {
                Index = 9,
                Text = "Tu lema de batalla sería...",
                Options = [
                    new() { Index = 0, Text = "La ofensiva es la mejor defensa" },
                    new() { Index = 1, Text = "Conocimiento es poder" },
                    new() { Index = 2, Text = "El que golpea primero gana" },
                    new() { Index = 3, Text = "Lo que no te mata te hace más fuerte" },
                ]
            },
        ];

        // Tabla de bonus por respuesta: [pregunta][opcion] = { str, int, spd, vit, end }
        private static readonly int[,,] StatBonuses = new int[10, 4, 5]
        {
            // Q0: ante enemy  [str, int, spd, vit, end]
            { { 3,0,0,0,0 }, { 0,3,0,0,0 }, { 0,0,3,0,0 }, { 0,0,0,3,0 } },
            // Q1: weapon
            { { 3,0,0,0,0 }, { 0,3,0,0,0 }, { 0,0,3,0,0 }, { 0,0,0,2,1 } },
            // Q2: long battle
            { { 0,0,0,0,3 }, { 0,0,0,3,0 }, { 3,0,0,0,0 }, { 0,3,0,0,0 } },
            // Q3: mission
            { { 2,0,0,1,0 }, { 0,2,0,0,1 }, { 0,0,2,0,1 }, { 0,0,1,2,0 } },
            // Q4: strength
            { { 3,0,0,0,0 }, { 0,3,0,0,0 }, { 0,0,3,0,0 }, { 0,0,0,0,3 } },
            // Q5: free time
            { { 3,0,0,0,0 }, { 0,3,0,0,0 }, { 0,0,3,0,0 }, { 0,0,0,0,3 } },
            // Q6: ally falls
            { { 3,0,0,0,0 }, { 0,3,0,0,0 }, { 0,0,3,0,0 }, { 0,0,0,3,0 } },
            // Q7: ideal victory
            { { 3,0,0,0,0 }, { 0,2,0,0,1 }, { 0,0,2,0,1 }, { 0,0,0,2,1 } },
            // Q8: fear
            { { 0,0,0,0,3 }, { 0,0,3,0,0 }, { 3,0,0,0,0 }, { 0,3,0,0,0 } },
            // Q9: motto
            { { 3,0,0,0,0 }, { 0,3,0,0,0 }, { 0,0,3,0,0 }, { 0,0,0,3,0 } },
        };

        // ── CRUD ─────────────────────────────────────────────────────────────

        public async Task<ServiceResult<List<GameCharacterDto>>> GetCharactersAsync(string userId)
        {
            var chars = await _context.GameCharacters
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.Level)
                .ThenByDescending(c => c.Experience)
                .ToListAsync();

            return ServiceResult<List<GameCharacterDto>>.Ok(chars.Select(ToDto).ToList());
        }

        public async Task<ServiceResult<GameCharacterDto>> GetCharacterAsync(int id, string userId)
        {
            var c = await _context.GameCharacters.FirstOrDefaultAsync(c => c.Id == id);
            if (c == null) return ServiceResult<GameCharacterDto>.NotFound("Personaje no encontrado.");
            if (c.UserId != userId) return ServiceResult<GameCharacterDto>.Forbidden("No tienes acceso a este personaje.");
            return ServiceResult<GameCharacterDto>.Ok(ToDto(c));
        }

        public async Task<ServiceResult<GameCharacterDto>> CreateCharacterAsync(string userId, CreateCharacterDto dto)
        {
            if (dto.Answers.Length != 10 || dto.Answers.Any(a => a < 0 || a > 3))
                return ServiceResult<GameCharacterDto>.BadRequest("El test requiere exactamente 10 respuestas (0-3).");

            var existing = await _context.GameCharacters.AnyAsync(c => c.UserId == userId);
            // Permitir múltiples personajes; el primero es el test, los demás se desbloquean después
            // Por ahora máximo 5 personajes por usuario
            var count = await _context.GameCharacters.CountAsync(c => c.UserId == userId);
            if (count >= 5)
                return ServiceResult<GameCharacterDto>.BadRequest("Has alcanzado el límite de 5 personajes.");

            var (str, intel, spd, vit, end) = CalculateStats(dto.Answers);
            var characterClass = DetermineClass(str, intel, spd, vit, end);

            var character = new GameCharacter
            {
                UserId       = userId,
                Name         = dto.Name.Trim(),
                Class        = characterClass,
                Level        = 1,
                Experience   = 0,
                Strength     = str,
                Intelligence = intel,
                Speed        = spd,
                Vitality     = vit,
                Endurance    = end,
                CreatedAt    = DateTime.UtcNow
            };

            _context.GameCharacters.Add(character);
            await _context.SaveChangesAsync();

            return ServiceResult<GameCharacterDto>.Ok(ToDto(character));
        }

        public async Task<ServiceResult<bool>> DeleteCharacterAsync(int id, string userId)
        {
            var c = await _context.GameCharacters.FirstOrDefaultAsync(c => c.Id == id);
            if (c == null) return ServiceResult<bool>.NotFound("Personaje no encontrado.");
            if (c.UserId != userId) return ServiceResult<bool>.Forbidden("No tienes acceso a este personaje.");

            _context.GameCharacters.Remove(c);
            await _context.SaveChangesAsync();
            return ServiceResult<bool>.Ok(true);
        }

        public async Task<ServiceResult<DailyProgressDto>> GetDailyProgressAsync(int characterId, string userId)
        {
            var c = await _context.GameCharacters.FirstOrDefaultAsync(c => c.Id == characterId);
            if (c == null) return ServiceResult<DailyProgressDto>.NotFound("Personaje no encontrado.");
            if (c.UserId != userId) return ServiceResult<DailyProgressDto>.Forbidden("No tienes acceso a este personaje.");

            var today    = DateOnly.FromDateTime(DateTime.UtcNow);
            var progress = await _context.DailyBattleProgresses
                .FirstOrDefaultAsync(d => d.CharacterId == characterId && d.Date == today);

            return ServiceResult<DailyProgressDto>.Ok(new DailyProgressDto
            {
                RankedBattlesPlayed  = progress?.RankedBattlesPlayed ?? 0,
                MaxRankedBattles     = progress?.MaxRankedBattles    ?? 5,
                HasRewardsAvailable  = progress == null || progress.HasRewardsAvailable
            });
        }

        public async Task<ServiceResult<List<CharacterBattleHistoryEntryDto>>> GetCharacterHistoryAsync(int characterId, string userId)
        {
            var c = await _context.GameCharacters.FirstOrDefaultAsync(c => c.Id == characterId);
            if (c == null) return ServiceResult<List<CharacterBattleHistoryEntryDto>>.NotFound("Personaje no encontrado.");
            if (c.UserId != userId) return ServiceResult<List<CharacterBattleHistoryEntryDto>>.Forbidden("No tienes acceso a este personaje.");

            var history = await _context.CharacterBattleHistories
                .Where(h => h.CharacterId == characterId)
                .OrderByDescending(h => h.PlayedAt)
                .Take(10)
                .Select(h => new CharacterBattleHistoryEntryDto
                {
                    Id           = h.Id,
                    OpponentName = h.OpponentName,
                    Won          = h.Won,
                    IsBot        = h.IsBot,
                    BotDifficulty = h.BotDifficulty,
                    PlayedAt     = h.PlayedAt
                })
                .ToListAsync();

            return ServiceResult<List<CharacterBattleHistoryEntryDto>>.Ok(history);
        }

        public async Task<ServiceResult<LevelUpOptionsDto>> GetLevelUpOptionsAsync(int characterId, string userId)
        {
            var c = await _context.GameCharacters.FirstOrDefaultAsync(c => c.Id == characterId);
            if (c == null) return ServiceResult<LevelUpOptionsDto>.NotFound("Personaje no encontrado.");
            if (c.UserId != userId) return ServiceResult<LevelUpOptionsDto>.Forbidden("No tienes acceso a este personaje.");
            if (c.PendingLevelUps <= 0) return ServiceResult<LevelUpOptionsDto>.BadRequest("No tienes subidas de nivel pendientes.");

            var (opt1, opt2) = GetLevelUpPair(c.Level, c.PendingLevelUps);
            return ServiceResult<LevelUpOptionsDto>.Ok(new LevelUpOptionsDto
            {
                Option1        = opt1,
                Option2        = opt2,
                PendingLevelUps = c.PendingLevelUps
            });
        }

        public async Task<ServiceResult<GameCharacterDto>> ApplyLevelUpAsync(int characterId, string userId, ApplyLevelUpDto dto)
        {
            var c = await _context.GameCharacters.FirstOrDefaultAsync(c => c.Id == characterId);
            if (c == null) return ServiceResult<GameCharacterDto>.NotFound("Personaje no encontrado.");
            if (c.UserId != userId) return ServiceResult<GameCharacterDto>.Forbidden("No tienes acceso a este personaje.");
            if (c.PendingLevelUps <= 0) return ServiceResult<GameCharacterDto>.BadRequest("No tienes subidas de nivel pendientes.");

            var (opt1, opt2) = GetLevelUpPair(c.Level, c.PendingLevelUps);
            bool valid = dto.StatKey == opt1.StatKey || dto.StatKey == opt2.StatKey;
            if (!valid) return ServiceResult<GameCharacterDto>.BadRequest("Estadística no válida para esta subida de nivel.");

            ApplyStat(c, dto.StatKey, 4);
            c.PendingLevelUps--;
            await _context.SaveChangesAsync();
            return ServiceResult<GameCharacterDto>.Ok(ToDto(c));
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private static (int str, int intel, int spd, int vit, int end) CalculateStats(int[] answers)
        {
            int str = 5, intel = 5, spd = 5, vit = 5, end = 5;

            for (int q = 0; q < 10; q++)
            {
                int a = answers[q];
                str   += StatBonuses[q, a, 0];
                intel += StatBonuses[q, a, 1];
                spd   += StatBonuses[q, a, 2];
                vit   += StatBonuses[q, a, 3];
                end   += StatBonuses[q, a, 4];
            }

            return (str, intel, spd, vit, end);
        }

        private static CharacterClass DetermineClass(int str, int intel, int spd, int vit, int end)
        {
            var stats = new[] { str, intel, spd, vit, end };
            int maxIdx = Array.IndexOf(stats, stats.Max());
            return maxIdx switch
            {
                0 => CharacterClass.Warrior,
                1 => CharacterClass.Mage,
                2 => CharacterClass.Rogue,
                3 => CharacterClass.Tank,
                4 => CharacterClass.Monk,
                _ => CharacterClass.Warrior
            };
        }

        private static GameCharacterDto ToDto(GameCharacter c) => new()
        {
            Id                   = c.Id,
            UserId               = c.UserId,
            Name                 = c.Name,
            Class                = (int)c.Class,
            ClassName            = c.Class.ToString(),
            Level                = c.Level,
            Experience           = c.Experience,
            ExperienceToNextLevel = c.ExperienceToNextLevel,
            PendingLevelUps      = c.PendingLevelUps,
            Strength             = c.Strength,
            Intelligence         = c.Intelligence,
            Speed                = c.Speed,
            Vitality             = c.Vitality,
            Endurance            = c.Endurance,
            MaxHealth            = c.MaxHealth,
            MaxStamina           = c.MaxStamina,
            CreatedAt            = c.CreatedAt
        };

        // Level-up pairs rotate by (level - pendingLevelUps - 1) % 5
        private static readonly (string Key, string Label)[][] LevelUpPairs =
        [
            [("Strength",     "Fuerza"),      ("Intelligence", "Inteligencia")],
            [("Speed",        "Velocidad"),   ("Vitality",     "Vitalidad")],
            [("Endurance",    "Resistencia"), ("Strength",     "Fuerza")],
            [("Intelligence", "Inteligencia"),("Speed",        "Velocidad")],
            [("Vitality",     "Vitalidad"),   ("Endurance",    "Resistencia")],
        ];

        private static (LevelUpOptionDto opt1, LevelUpOptionDto opt2) GetLevelUpPair(int level, int pendingLevelUps)
        {
            int idx = (level - pendingLevelUps - 1 + 500) % 5;
            var pair = LevelUpPairs[idx];
            return (
                new LevelUpOptionDto { StatKey = pair[0].Key, Label = pair[0].Label, Amount = 4 },
                new LevelUpOptionDto { StatKey = pair[1].Key, Label = pair[1].Label, Amount = 4 }
            );
        }

        private static void ApplyStat(GameCharacter c, string statKey, int amount)
        {
            switch (statKey)
            {
                case "Strength":     c.Strength     += amount; break;
                case "Intelligence": c.Intelligence += amount; break;
                case "Speed":        c.Speed        += amount; break;
                case "Vitality":     c.Vitality     += amount; break;
                case "Endurance":    c.Endurance    += amount; break;
            }
        }
    }
}

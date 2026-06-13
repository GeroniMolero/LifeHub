using System.Text.Json;
using LifeHub.Data;
using LifeHub.DTOs;
using LifeHub.Models;
using Microsoft.EntityFrameworkCore;

namespace LifeHub.Services.Games
{
    public class BattleService : IBattleService
    {
        private readonly ApplicationDbContext _context;
        private static readonly Random _rng = new();

        public BattleService(ApplicationDbContext context)
        {
            _context = context;
        }

        // ── Start battles ────────────────────────────────────────────────────

        public async Task<ServiceResult<BattleSessionDto>> StartBotBattleAsync(string userId, StartBotBattleDto dto)
        {
            var attacker = await _context.GameCharacters
                .FirstOrDefaultAsync(c => c.Id == dto.CharacterId && c.UserId == userId);

            if (attacker == null)
                return ServiceResult<BattleSessionDto>.NotFound("Personaje no encontrado.");

            var hasRewards = await CheckAndUpdateDailyProgress(attacker.Id);
            var difficulty = (BotDifficulty)dto.Difficulty;

            var (bStr, bInt, bSpd, bVit, bEnd) = BotService.GenerateBotStats(attacker.Level, difficulty);
            var botChar = new GameCharacter
            {
                Id           = -1,
                UserId       = "bot",
                Name         = BotName(difficulty),
                Class        = CharacterClass.Warrior,
                Level        = attacker.Level,
                Strength     = bStr,
                Intelligence = bInt,
                Speed        = bSpd,
                Vitality     = bVit,
                Endurance    = bEnd,
            };

            // En batallas contra bot, el jugador siempre es "attacker".
            // La velocidad solo afecta el % de esquiva, no el orden de turnos.
            var botMeta = new { BotStats = new { bStr, bInt, bSpd, bVit, bEnd } };

            var session = new BattleSession
            {
                AttackerCharacterId    = attacker.Id,
                AttackerCharacter      = attacker,
                IsBot                  = true,
                BotDifficulty          = difficulty,
                Status                 = BattleStatus.InProgress,
                CurrentTurn            = 1,
                AttackerCurrentHp      = attacker.MaxHealth,
                DefenderCurrentHp      = botChar.MaxHealth,
                AttackerCurrentStamina = attacker.MaxStamina,
                DefenderCurrentStamina = botChar.MaxStamina,
                CurrentActorSide       = "attacker",
                IsRanked               = hasRewards,
                TurnLogJson            = JsonSerializer.Serialize(new object[] { botMeta }),
            };

            _context.BattleSessions.Add(session);
            await _context.SaveChangesAsync();

            session.DefenderCharacter = botChar;
            return ServiceResult<BattleSessionDto>.Ok(ToDto(session));
        }

        public async Task<ServiceResult<BattleSessionDto>> ChallengePlayerAsync(string userId, ChallengePlayerDto dto)
        {
            var attacker = await _context.GameCharacters
                .FirstOrDefaultAsync(c => c.Id == dto.AttackerCharacterId && c.UserId == userId);

            if (attacker == null)
                return ServiceResult<BattleSessionDto>.NotFound("Tu personaje no fue encontrado.");

            var defender = await _context.GameCharacters
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.Id == dto.DefenderCharacterId);

            if (defender == null)
                return ServiceResult<BattleSessionDto>.NotFound("El personaje retado no existe.");

            if (defender.UserId == userId)
                return ServiceResult<BattleSessionDto>.BadRequest("No puedes retarte a ti mismo.");

            var existingActive = await _context.BattleSessions.AnyAsync(b =>
                b.Status == BattleStatus.WaitingForOpponent &&
                b.AttackerCharacterId == dto.AttackerCharacterId);

            if (existingActive)
                return ServiceResult<BattleSessionDto>.Conflict("Ya tienes un reto pendiente sin responder.");

            var hasRewards   = await CheckAndUpdateDailyProgress(attacker.Id);
            string firstSide = attacker.Speed >= defender.Speed ? "attacker" : "defender";

            var session = new BattleSession
            {
                AttackerCharacterId    = attacker.Id,
                AttackerCharacter      = attacker,
                DefenderCharacterId    = defender.Id,
                DefenderCharacter      = defender,
                IsBot                  = false,
                Status                 = BattleStatus.WaitingForOpponent,
                CurrentTurn            = 1,
                AttackerCurrentHp      = attacker.MaxHealth,
                DefenderCurrentHp      = defender.MaxHealth,
                AttackerCurrentStamina = attacker.MaxStamina,
                DefenderCurrentStamina = defender.MaxStamina,
                CurrentActorSide       = firstSide,
                IsRanked               = hasRewards,
            };

            _context.BattleSessions.Add(session);
            await _context.SaveChangesAsync();

            return ServiceResult<BattleSessionDto>.Ok(ToDto(session));
        }

        public async Task<ServiceResult<BattleSessionDto>> AcceptChallengeAsync(string userId, int battleSessionId)
        {
            var session = await LoadSession(battleSessionId);
            if (session == null)
                return ServiceResult<BattleSessionDto>.NotFound("Batalla no encontrada.");

            if (session.DefenderCharacter?.UserId != userId)
                return ServiceResult<BattleSessionDto>.Forbidden("No eres el destinatario de este reto.");

            if (session.Status != BattleStatus.WaitingForOpponent)
                return ServiceResult<BattleSessionDto>.BadRequest("Este reto ya no está disponible.");

            session.Status = BattleStatus.InProgress;
            await _context.SaveChangesAsync();

            return ServiceResult<BattleSessionDto>.Ok(ToDto(session));
        }

        // ── Get ──────────────────────────────────────────────────────────────

        public async Task<ServiceResult<BattleSessionDto>> GetBattleAsync(int battleSessionId, string userId)
        {
            var session = await LoadSession(battleSessionId);
            if (session == null)
                return ServiceResult<BattleSessionDto>.NotFound("Batalla no encontrada.");

            if (!IsParticipant(session, userId))
                return ServiceResult<BattleSessionDto>.Forbidden("No tienes acceso a esta batalla.");

            if (session.IsBot && session.DefenderCharacter == null)
                session.DefenderCharacter = ReconstituteBotChar(session);

            return ServiceResult<BattleSessionDto>.Ok(ToDto(session));
        }

        public async Task<ServiceResult<List<BattleSessionDto>>> GetBattleHistoryAsync(string userId, int page, int pageSize)
        {
            var charIds = await _context.GameCharacters
                .Where(c => c.UserId == userId)
                .Select(c => c.Id)
                .ToListAsync();

            var sessions = await _context.BattleSessions
                .Include(b => b.AttackerCharacter)
                .Include(b => b.DefenderCharacter)
                .Where(b => charIds.Contains(b.AttackerCharacterId) ||
                            (b.DefenderCharacterId.HasValue && charIds.Contains(b.DefenderCharacterId.Value)))
                .Where(b => b.Status == BattleStatus.Completed || b.Status == BattleStatus.Abandoned)
                .OrderByDescending(b => b.StartedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            foreach (var s in sessions.Where(s => s.IsBot && s.DefenderCharacter == null))
                s.DefenderCharacter = ReconstituteBotChar(s);

            return ServiceResult<List<BattleSessionDto>>.Ok(sessions.Select(s => ToDto(s)).ToList());
        }

        // ── Process turn ─────────────────────────────────────────────────────

        public async Task<ServiceResult<(BattleSessionDto session, bool battleEnded)>> ProcessTurnAsync(
            string userId, SubmitActionDto dto)
        {
            var session = await LoadSession(dto.BattleSessionId);
            if (session == null)
                return ServiceResult<(BattleSessionDto, bool)>.NotFound("Batalla no encontrada.");

            if (session.Status != BattleStatus.InProgress)
                return ServiceResult<(BattleSessionDto, bool)>.BadRequest("Esta batalla no está en curso.");

            bool userIsAttacker = session.AttackerCharacter.UserId == userId;
            bool userIsDefender = !session.IsBot && session.DefenderCharacter?.UserId == userId;

            if (!userIsAttacker && !userIsDefender)
                return ServiceResult<(BattleSessionDto, bool)>.Forbidden("No eres participante de esta batalla.");

            // En PvP verificar turno; en bot battle el jugador siempre actúa como "attacker"
            if (!session.IsBot)
            {
                string userSide = userIsAttacker ? "attacker" : "defender";
                if (session.CurrentActorSide != userSide)
                    return ServiceResult<(BattleSessionDto, bool)>.BadRequest("No es tu turno.");
            }

            if (!IsValidAction(dto.Action))
                return ServiceResult<(BattleSessionDto, bool)>.BadRequest("Acción no válida.");

            GameCharacter? botChar = session.IsBot ? ReconstituteBotChar(session) : null;

            var turnLog = DeserializeTurnLog(session.TurnLogJson);

            // Acción del jugador
            string playerSide = userIsAttacker ? "attacker" : "defender";
            var playerTurn = ApplyAction(session, botChar, playerSide, dto.Action, session.CurrentTurn);
            turnLog.Add(playerTurn);
            session.CurrentTurn++;

            bool battleEnded = session.AttackerCurrentHp <= 0 || session.DefenderCurrentHp <= 0;

            // Respuesta inmediata del bot
            if (!battleEnded && session.IsBot)
            {
                string botSide  = "defender";
                string botAction = BotService.DecideAction(session, botIsAttacker: false, botChar);
                var botTurn     = ApplyAction(session, botChar, botSide, botAction, session.CurrentTurn);
                turnLog.Add(botTurn);
                session.CurrentTurn++;
                battleEnded = session.AttackerCurrentHp <= 0 || session.DefenderCurrentHp <= 0;
                // Restaurar turno al jugador para el siguiente round
                session.CurrentActorSide = "attacker";
            }

            var meta = DeserializeFirstMeta(session.TurnLogJson);
            session.TurnLogJson = SerializeTurnLog(turnLog, meta);

            if (battleEnded)
                await FinalizeBattle(session);

            await _context.SaveChangesAsync();

            return ServiceResult<(BattleSessionDto, bool)>.Ok((ToDto(session, botChar), battleEnded));
        }

        // ── Combat logic ─────────────────────────────────────────────────────

        private static BattleTurnDto ApplyAction(BattleSession session, GameCharacter? botChar, string actorSide, string action, int turnNumber)
        {
            var effectiveDefender = (botChar ?? session.DefenderCharacter)!;
            bool actorIsAttacker  = actorSide == "attacker";
            var actor             = actorIsAttacker ? session.AttackerCharacter : effectiveDefender;
            var target            = actorIsAttacker ? effectiveDefender : session.AttackerCharacter;
            int actorStamina      = actorIsAttacker ? session.AttackerCurrentStamina : session.DefenderCurrentStamina;
            bool targetDefending  = actorIsAttacker ? session.DefenderDefending : session.AttackerDefending;

            int damage  = 0;
            bool dodged = false;
            string desc;

            double dodgeChance = Math.Min(0.15, (double)target.Speed / (target.Speed + actor.Speed + 1) * 0.25);

            switch (action)
            {
                case "PowerAttack":
                    if (actorStamina < 20)
                    {
                        damage = Math.Max(1, actor.Strength * 3 + _rng.Next(1, actor.Strength + 1));
                        if (targetDefending) damage = (int)(damage * 0.5);
                        desc = $"{actor.Name} intenta Ataque Potente sin stamina. Golpe básico: {damage} daño.";
                    }
                    else
                    {
                        damage = Math.Max(1, (int)(actor.Strength * 5.5) + _rng.Next(1, actor.Strength * 2 + 1));
                        if (targetDefending) damage = (int)(damage * 0.5);
                        ConsumeStamina(session, actorIsAttacker, 20);
                        desc = $"{actor.Name} lanza un Ataque Potente causando {damage} daño.";
                    }
                    break;

                case "Defend":
                    SetDefending(session, actorIsAttacker, true);
                    desc = $"{actor.Name} adopta posición defensiva.";
                    break;

                case "SpecialSkill":
                    if (actorStamina < 30)
                    {
                        damage = Math.Max(1, actor.Strength * 3 + _rng.Next(1, actor.Strength + 1));
                        if (targetDefending) damage = (int)(damage * 0.5);
                        desc = $"{actor.Name} no tiene stamina para la habilidad. Golpe básico: {damage} daño.";
                    }
                    else
                    {
                        damage = Math.Max(1, (int)(actor.Intelligence * 4.5) + _rng.Next(1, actor.Intelligence * 2 + 1));
                        if (targetDefending) damage = (int)(damage * 0.75);
                        ConsumeStamina(session, actorIsAttacker, 30);
                        desc = $"{actor.Name} usa {SkillName(actor.Class)} infligiendo {damage} daño.";
                    }
                    break;

                default: // BasicAttack
                    if (_rng.NextDouble() < dodgeChance)
                    {
                        dodged = true;
                        desc   = $"{actor.Name} ataca, pero {target.Name} esquiva el golpe.";
                    }
                    else
                    {
                        damage = Math.Max(1, actor.Strength * 3 + _rng.Next(1, actor.Strength + 1));
                        if (targetDefending) damage = (int)(damage * 0.5);
                        desc = $"{actor.Name} golpea a {target.Name} causando {damage} daño.";
                    }
                    break;
            }

            // Limpiar defensa del actor si realiza una acción ofensiva
            if (action != "Defend")
                SetDefending(session, actorIsAttacker, false);

            // Aplicar daño al objetivo
            if (damage > 0)
            {
                if (actorIsAttacker)
                    session.DefenderCurrentHp = Math.Max(0, session.DefenderCurrentHp - damage);
                else
                    session.AttackerCurrentHp = Math.Max(0, session.AttackerCurrentHp - damage);
            }

            // En PvP: cambiar turno al oponente
            if (!session.IsBot)
                session.CurrentActorSide = actorSide == "attacker" ? "defender" : "attacker";

            return new BattleTurnDto
            {
                TurnNumber      = turnNumber,
                ActorSide       = actorSide,
                Action          = action,
                DamageDealt     = damage,
                AttackerHpAfter = session.AttackerCurrentHp,
                DefenderHpAfter = session.DefenderCurrentHp,
                Dodged          = dodged,
                Description     = desc
            };
        }

        private async Task FinalizeBattle(BattleSession session)
        {
            session.Status      = BattleStatus.Completed;
            session.CompletedAt = DateTime.UtcNow;

            bool attackerWon = session.DefenderCurrentHp <= 0;
            session.WinnerCharacterId = attackerWon
                ? session.AttackerCharacterId
                : session.DefenderCharacterId;

            GameCharacter? botChar = session.IsBot ? ReconstituteBotChar(session) : null;
            await SaveCharacterHistory(session, botChar);

            if (!session.IsRanked) return;

            var winner = await _context.GameCharacters
                .FirstOrDefaultAsync(c => c.Id == session.WinnerCharacterId);
            var loserId = attackerWon ? session.DefenderCharacterId : (int?)session.AttackerCharacterId;
            var loser   = loserId.HasValue
                ? await _context.GameCharacters.FirstOrDefaultAsync(c => c.Id == loserId.Value)
                : null;

            if (winner != null) GrantExperience(winner, 100);
            if (loser  != null) GrantExperience(loser,  20);

            session.RewardsGranted = true;
        }

        private static void GrantExperience(GameCharacter character, int xp)
        {
            character.Experience += xp;
            while (character.Experience >= character.ExperienceToNextLevel)
            {
                character.Experience -= character.ExperienceToNextLevel;
                character.Level++;
                character.PendingLevelUps++;
            }
        }

        private async Task SaveCharacterHistory(BattleSession session, GameCharacter? botChar)
        {
            bool attackerWon = session.DefenderCurrentHp <= 0;
            string defenderName = botChar?.Name
                ?? session.DefenderCharacter?.Name
                ?? "Desconocido";

            await AddHistoryEntry(
                characterId:  session.AttackerCharacterId,
                opponentName: defenderName,
                won:          attackerWon,
                isBot:        session.IsBot,
                botDifficulty: (int)session.BotDifficulty
            );

            if (!session.IsBot && session.DefenderCharacterId.HasValue)
            {
                await AddHistoryEntry(
                    characterId:  session.DefenderCharacterId.Value,
                    opponentName: session.AttackerCharacter.Name,
                    won:          !attackerWon,
                    isBot:        false,
                    botDifficulty: 0
                );
            }
        }

        private async Task AddHistoryEntry(int characterId, string opponentName, bool won, bool isBot, int botDifficulty)
        {
            var count = await _context.CharacterBattleHistories.CountAsync(h => h.CharacterId == characterId);
            if (count >= 10)
            {
                var oldest = await _context.CharacterBattleHistories
                    .Where(h => h.CharacterId == characterId)
                    .OrderBy(h => h.PlayedAt)
                    .FirstAsync();
                _context.CharacterBattleHistories.Remove(oldest);
            }

            _context.CharacterBattleHistories.Add(new CharacterBattleHistory
            {
                CharacterId  = characterId,
                OpponentName = opponentName,
                Won          = won,
                IsBot        = isBot,
                BotDifficulty = botDifficulty,
                PlayedAt     = DateTime.UtcNow
            });
        }

        private async Task<bool> CheckAndUpdateDailyProgress(int characterId)
        {
            var today    = DateOnly.FromDateTime(DateTime.UtcNow);
            var progress = await _context.DailyBattleProgresses
                .FirstOrDefaultAsync(d => d.CharacterId == characterId && d.Date == today);

            if (progress == null)
            {
                progress = new DailyBattleProgress { CharacterId = characterId, Date = today };
                _context.DailyBattleProgresses.Add(progress);
            }

            bool hasRewards = progress.HasRewardsAvailable;
            if (hasRewards) progress.RankedBattlesPlayed++;
            await _context.SaveChangesAsync();
            return hasRewards;
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private async Task<BattleSession?> LoadSession(int id) =>
            await _context.BattleSessions
                .Include(b => b.AttackerCharacter)
                .Include(b => b.DefenderCharacter)
                .FirstOrDefaultAsync(b => b.Id == id);

        private static bool IsParticipant(BattleSession s, string userId) =>
            s.AttackerCharacter.UserId == userId ||
            (!s.IsBot && s.DefenderCharacter?.UserId == userId);

        private static bool IsValidAction(string action) =>
            action is "BasicAttack" or "PowerAttack" or "Defend" or "SpecialSkill";

        private static void ConsumeStamina(BattleSession s, bool isAttacker, int amount)
        {
            if (isAttacker) s.AttackerCurrentStamina = Math.Max(0, s.AttackerCurrentStamina - amount);
            else            s.DefenderCurrentStamina = Math.Max(0, s.DefenderCurrentStamina - amount);
        }

        private static void SetDefending(BattleSession s, bool isAttacker, bool value)
        {
            if (isAttacker) s.AttackerDefending = value;
            else            s.DefenderDefending = value;
        }

        private static string SkillName(CharacterClass cls) => cls switch
        {
            CharacterClass.Warrior => "Golpe Devastador",
            CharacterClass.Mage    => "Bola de Fuego",
            CharacterClass.Rogue   => "Ataque Furtivo",
            CharacterClass.Tank    => "Golpe de Escudo",
            CharacterClass.Monk    => "Flujo de Ki",
            _                      => "Habilidad Especial"
        };

        private static string BotName(BotDifficulty d) => d switch
        {
            BotDifficulty.Easy   => "Aprendiz",
            BotDifficulty.Medium => "Guerrero",
            BotDifficulty.Hard   => "Campeón",
            _                    => "Bot"
        };

        private static List<BattleTurnDto> DeserializeTurnLog(string json)
        {
            try
            {
                var turns = new List<BattleTurnDto>();
                using var doc = JsonDocument.Parse(json);
                foreach (var el in doc.RootElement.EnumerateArray())
                    if (el.TryGetProperty("TurnNumber", out _))
                        turns.Add(JsonSerializer.Deserialize<BattleTurnDto>(el.GetRawText())!);
                return turns;
            }
            catch { return []; }
        }

        private static object? DeserializeFirstMeta(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var first = doc.RootElement.EnumerateArray().FirstOrDefault();
                if (first.ValueKind != JsonValueKind.Undefined && first.TryGetProperty("BotStats", out _))
                    return JsonSerializer.Deserialize<object>(first.GetRawText());
                return null;
            }
            catch { return null; }
        }

        private static string SerializeTurnLog(List<BattleTurnDto> turns, object? meta)
        {
            var items = new List<object>();
            if (meta != null) items.Add(meta);
            items.AddRange(turns.Cast<object>());
            return JsonSerializer.Serialize(items);
        }

        private static GameCharacter ReconstituteBotChar(BattleSession session)
        {
            try
            {
                using var doc = JsonDocument.Parse(session.TurnLogJson);
                var first = doc.RootElement.EnumerateArray().FirstOrDefault();
                if (first.TryGetProperty("BotStats", out var bs))
                {
                    return new GameCharacter
                    {
                        Id = -1, UserId = "bot",
                        Name         = BotName(session.BotDifficulty),
                        Class        = CharacterClass.Warrior,
                        Level        = session.AttackerCharacter.Level,
                        Strength     = bs.GetProperty("bStr").GetInt32(),
                        Intelligence = bs.GetProperty("bInt").GetInt32(),
                        Speed        = bs.GetProperty("bSpd").GetInt32(),
                        Vitality     = bs.GetProperty("bVit").GetInt32(),
                        Endurance    = bs.GetProperty("bEnd").GetInt32(),
                    };
                }
            }
            catch { }

            var (s, i, sp, v, e) = BotService.GenerateBotStats(session.AttackerCharacter.Level, session.BotDifficulty);
            return new GameCharacter { Id = -1, UserId = "bot", Name = "Bot", Strength = s, Intelligence = i, Speed = sp, Vitality = v, Endurance = e };
        }

        private static GameCharacterDto CharToDto(GameCharacter c) => new()
        {
            Id = c.Id, UserId = c.UserId, Name = c.Name,
            Class = (int)c.Class, ClassName = c.Class.ToString(),
            Level = c.Level, Experience = c.Experience,
            ExperienceToNextLevel = c.ExperienceToNextLevel,
            PendingLevelUps = c.PendingLevelUps,
            Strength = c.Strength, Intelligence = c.Intelligence,
            Speed = c.Speed, Vitality = c.Vitality, Endurance = c.Endurance,
            MaxHealth = c.MaxHealth, MaxStamina = c.MaxStamina,
            CreatedAt = c.CreatedAt
        };

        private static BattleSessionDto ToDto(BattleSession b, GameCharacter? botChar = null) => new()
        {
            Id                     = b.Id,
            AttackerCharacter      = CharToDto(b.AttackerCharacter),
            DefenderCharacter      = b.DefenderCharacter != null ? CharToDto(b.DefenderCharacter)
                                   : botChar != null              ? CharToDto(botChar)
                                   : null,
            IsBot                  = b.IsBot,
            BotDifficulty          = (int)b.BotDifficulty,
            Status                 = (int)b.Status,
            CurrentTurn            = b.CurrentTurn,
            AttackerCurrentHp      = b.AttackerCurrentHp,
            DefenderCurrentHp      = b.DefenderCurrentHp,
            AttackerCurrentStamina = b.AttackerCurrentStamina,
            DefenderCurrentStamina = b.DefenderCurrentStamina,
            AttackerDefending      = b.AttackerDefending,
            DefenderDefending      = b.DefenderDefending,
            CurrentActorSide       = b.CurrentActorSide,
            WinnerCharacterId      = b.WinnerCharacterId,
            RewardsGranted         = b.RewardsGranted,
            IsRanked               = b.IsRanked,
            TurnLog                = DeserializeTurnLog(b.TurnLogJson),
            StartedAt              = b.StartedAt,
            CompletedAt            = b.CompletedAt,
        };
    }
}

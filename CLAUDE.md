# LifeHub — Contexto para Claude Code

## Proyecto

TFG de Gerónimo Molero Rodríguez. Aplicación web full-stack: .NET 10 backend, Angular 22 frontend, SQL Server, Docker.
Rama principal de trabajo activa: `feature/suite-games`.

## Reglas de commit

- **Nunca** incluir `Co-Authored-By` ni referencias a Claude en mensajes de commit.
- Mensajes en español, formato convencional (`feat:`, `fix:`, `docs:`, etc.).
- Nunca hacer push sin que el usuario lo pida explícitamente.

## Entornos Docker

| Entorno | Compose file | Puerto | Containers |
|---------|-------------|--------|-----------|
| Local (en uso) | `docker-compose.local.yml` | 8090 | `lifehub-backend-local`, `lifehub-frontend-local`, `lifehub-sql-local` |
| Dev | `docker-compose.dev.yml` | — | `lifehub-backend-dev`, `lifehub-sql-dev` |
| Producción | `docker-compose.yml` | — | No tocar sin pedirlo |

Para rebuild: `docker compose -f docker-compose.local.yml build --no-cache <backend|frontend>` y luego `up -d`.
Las migraciones EF se aplican automáticamente en startup.

---

## Suite de juegos (`/games`)

### Arquitectura

Dos layouts Angular en la misma SPA: `MainLayoutComponent` (LifeHub principal) y `GamesLayoutComponent` (juegos). Comparten JWT/usuario. No hay segundo container ni nuevo dominio — solo rutas distintas.

**Rutas:**
```
/games              → GamesLobbyComponent
/games/create       → CharacterCreationComponent
/games/battle/:id   → BattleArenaComponent
/games/profile/:id  → PublicUserComponent  ← NO ProfileComponent (ese redirige a /profile)
```

**Header de juegos:** `GamesLayoutComponent` tiene header inline (no usa `app-layout-header`). El lobby empuja los chips de personaje via `GamesHeaderStateService`; al salir del lobby llama `clear()` y desaparecen. Título via `LayoutHeaderStateService.setOverride({ title: 'Lobby' })`.

### Patrón crítico — bot character (FK)

El bot **no tiene** `GameCharacter` real en BD. `BattleSession.DefenderCharacter` es siempre NULL para batallas bot.

**NUNCA** hacer `session.DefenderCharacter = botChar` antes de `SaveChangesAsync` → viola FK.

Patrón correcto en `ProcessTurnAsync`:
```csharp
GameCharacter? botChar = session.IsBot ? ReconstituteBotChar(session) : null;
// Pasar botChar explícitamente a:
ApplyAction(session, botChar, side, action, turn)
BotService.DecideAction(session, false, botChar)
ToDto(session, botChar)   // parámetro opcional
```

### Patrón de servicios backend

- `ServiceResult<T>` → `ToActionResult(result)` es método **protegido** en `ApiControllerBase`, no extensión.
- Todos los controllers extienden `ApiControllerBase`.
- `ICharacterService` e `IBattleService` registrados en `Program.cs` como Scoped.

### Archivos backend relevantes

- `Services/Games/BattleService.cs` — lógica de combate, turn processing, historial, level-up
- `Services/Games/CharacterService.cs` — CRUD, test creación, daily progress, level-up options/apply
- `Services/Games/BotService.cs` — `DecideAction(session, botIsAttacker, botChar?)`
- `Hubs/BattleHub.cs` — SignalR grupos `battle-{id}`, eventos: BattleState/TurnProcessed/BattleEnded/Error
- `Models/GameCharacter.cs` — stats, `PendingLevelUps`, `MaxHealth`/`MaxStamina` (computed)
- `Models/DailyBattleProgress.cs` — por **personaje** (`CharacterId` FK), no por usuario
- `Models/CharacterBattleHistory.cs` — circular máx 10 por personaje

### Level-up

`GrantExperience` solo hace `Level++; PendingLevelUps++`. Las stats **no suben automáticamente**.
El jugador elige entre 2 opciones (+4 a una stat) vía `POST /api/characters/{id}/level-up`.
Opciones rotan en 5 pares según `(level - pendingLevelUps - 1) % 5`.
Mientras `PendingLevelUps > 0`, los botones de batalla están deshabilitados.

### Archivos frontend relevantes

- `services/games-header-state.service.ts` — conecta lobby ↔ layout para chips de personaje
- `pages/games/games-lobby/` — ficha RPG: avatar emoji por clase, barras stats coloreadas, sección Arena
- `pages/games/battle-arena/` — conecta SignalR en `ngOnInit`, desconecta en `ngOnDestroy`
- `models/game.model.ts` — `GameCharacter` (con `pendingLevelUps`), `BattleSession`, `LevelUpOptions`, `CharacterBattleHistoryEntry`

### Diseño lobby

Grid 2 col: izquierda (avatar + stat bars + XP) | derecha (nombre + Arena panel + historial).
Iconos por clase: Warrior⚔️ Mage🔮 Rogue🗡️ Tank🛡️ Monk🥋.
Barras stats: str=rojo, int=índigo, spd=verde, vit=rosa, end=ámbar. Escala relativa al stat máximo del personaje.

---

## Roadmap de juegos (ideas del usuario, no implementado)

1. **Ilustraciones** — avatares de personaje y fondo de arena de combate
2. **Sistema de combate profundo** — qué stat influye en qué (daño, vida, orden de turno, esquiva…)
3. **Tabla de habilidades** en BD — desbloqueables por retos/logros (ej: "sobrevivir 5 combates" → habilidad "Última Oportunidad": si un golpe te mataría con ≥50 HP, quedas a 1 HP)
4. **Armas y hechizos** obtenibles
5. **PvP contra amigos** (el endpoint backend existe, falta flujo UI completo)
6. **Dificultad bot mejorada** — ahora mismo es fácil ganar
7. **Identidad de personaje** — que las combinaciones de habilidades + stats creen estilos de juego distintos; que luchar con un personaje se sienta diferente a luchar con otro

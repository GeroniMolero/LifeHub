import { ChangeDetectionStrategy, Component, DestroyRef, OnDestroy, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { GameService } from '../../../services/game.service';
import { ToastService } from '../../../services/toast.service';
import { ConfirmationService } from '../../../services/confirmation.service';
import { LayoutHeaderStateService } from '../../../services/layout-header-state.service';
import { GamesHeaderStateService } from '../../../services/games-header-state.service';
import {
  GameCharacter,
  DailyProgress,
  CharacterBattleHistoryEntry,
  LevelUpOptions,
  CharacterClassNames,
  BotDifficultyNames,
} from '../../../models/game.model';

@Component({
  selector: 'app-games-lobby',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.Default,
  imports: [CommonModule, RouterModule],
  templateUrl: './games-lobby.component.html',
  styleUrls: ['./games-lobby.component.scss']
})
export class GamesLobbyComponent implements OnInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);

  characters: GameCharacter[] = [];
  selectedCharacter: GameCharacter | null = null;
  dailyProgress: DailyProgress | null = null;
  levelUpOptions: LevelUpOptions | null = null;
  battleHistory: CharacterBattleHistoryEntry[] = [];

  loading = false;
  loadingDetail = false;
  startingBattle = false;

  readonly classNames = CharacterClassNames;
  readonly difficultyNames = BotDifficultyNames;
  readonly difficulties = [
    { value: 0, label: 'Fácil' },
    { value: 1, label: 'Medio' },
    { value: 2, label: 'Difícil' },
  ];
  readonly classIcons: Record<number, string> = {
    0: '⚔️', 1: '🔮', 2: '🗡️', 3: '🛡️', 4: '🥋'
  };

  get statList() {
    if (!this.selectedCharacter) return [];
    const c = this.selectedCharacter;
    return [
      { key: 'str', label: 'Fuerza',       value: c.strength },
      { key: 'int', label: 'Inteligencia', value: c.intelligence },
      { key: 'spd', label: 'Velocidad',    value: c.speed },
      { key: 'vit', label: 'Vitalidad',    value: c.vitality },
      { key: 'end', label: 'Resistencia',  value: c.endurance },
    ];
  }

  statPercent(value: number): number {
    const max = Math.max(...(this.statList.map(s => s.value)), 1);
    return Math.min(100, Math.round((value / Math.max(max, 20)) * 100));
  }

  get battlesRemaining(): number {
    if (!this.dailyProgress) return 5;
    return Math.max(0, this.dailyProgress.maxRankedBattles - this.dailyProgress.rankedBattlesPlayed);
  }

  constructor(
    private gameService: GameService,
    private toast: ToastService,
    private confirmation: ConfirmationService,
    private router: Router,
    private layoutHeader: LayoutHeaderStateService,
    private gamesHeader: GamesHeaderStateService
  ) {}

  ngOnInit(): void {
    this.layoutHeader.setOverride({ title: 'Lobby' });

    // React to chip clicks from the header
    this.gamesHeader.characterSelected$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(id => {
        const char = this.characters.find(c => c.id === id);
        if (char) this.selectCharacter(char);
      });

    this.loadCharacters();
  }

  ngOnDestroy(): void {
    this.gamesHeader.clear();
    this.layoutHeader.clearOverride();
  }

  selectCharacter(char: GameCharacter): void {
    this.selectedCharacter = char;
    this.gamesHeader.updateSelectedId(char.id);
    this.loadCharacterDetail(char.id);
  }

  startBotBattle(difficulty: number): void {
    if (!this.selectedCharacter) {
      this.toast.error('Selecciona un personaje primero.');
      return;
    }
    if (this.selectedCharacter.pendingLevelUps > 0) {
      this.toast.error('Debes aplicar tu subida de nivel antes de combatir.');
      return;
    }
    this.startingBattle = true;
    this.gameService.startBotBattle(this.selectedCharacter.id, difficulty)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: session => {
          this.startingBattle = false;
          this.router.navigate(['/games/battle', session.id]);
        },
        error: () => {
          this.startingBattle = false;
          this.toast.error('No se pudo iniciar la batalla.');
        }
      });
  }

  applyLevelUp(statKey: string): void {
    if (!this.selectedCharacter) return;
    const charId = this.selectedCharacter.id;
    this.gameService.applyLevelUp(charId, statKey)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: updatedChar => {
          const idx = this.characters.findIndex(c => c.id === charId);
          if (idx >= 0) this.characters[idx] = updatedChar;
          this.selectedCharacter = updatedChar;
          this.gamesHeader.setCharacters(this.characters, charId, this.characters.length < 5);
          this.loadCharacterDetail(charId);
          this.toast.success('¡Estadística mejorada!');
        },
        error: () => this.toast.error('No se pudo aplicar la subida de nivel.')
      });
  }

  deleteCharacter(character: GameCharacter): void {
    if (!this.confirmation.confirmDelete(character.name)) return;
    this.gameService.deleteCharacter(character.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.characters = this.characters.filter(c => c.id !== character.id);
          if (this.selectedCharacter?.id === character.id) {
            this.selectedCharacter = null;
            this.dailyProgress = null;
            this.levelUpOptions = null;
            this.battleHistory = [];
            const next = this.characters[0] ?? null;
            this.gamesHeader.setCharacters(this.characters, next?.id ?? null, this.characters.length < 5);
            if (next) this.selectCharacter(next);
          } else {
            this.gamesHeader.setCharacters(this.characters, this.selectedCharacter?.id ?? null, this.characters.length < 5);
          }
          this.toast.success('Personaje eliminado.');
        },
        error: () => this.toast.error('No se pudo eliminar el personaje.')
      });
  }

  xpPercent(character: GameCharacter): number {
    return Math.min(100, Math.round((character.experience / character.experienceToNextLevel) * 100));
  }

  className(character: GameCharacter): string {
    return this.classNames[character.class] ?? character.className;
  }

  canCreateMore(): boolean {
    return this.characters.length < 5;
  }

  private loadCharacters(): void {
    this.loading = true;
    this.gameService.getCharacters()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: chars => {
          this.characters = chars;
          this.loading = false;
          const firstId = chars.length > 0 ? chars[0].id : null;
          this.gamesHeader.setCharacters(chars, firstId, chars.length < 5);
          if (chars.length > 0) {
            this.selectCharacter(chars[0]);
          }
        },
        error: () => {
          this.toast.error('No se pudieron cargar los personajes.');
          this.loading = false;
        }
      });
  }

  private loadCharacterDetail(characterId: number): void {
    this.loadingDetail = true;
    this.dailyProgress = null;
    this.levelUpOptions = null;
    this.battleHistory = [];

    const char = this.characters.find(c => c.id === characterId);
    const hasPending = (char?.pendingLevelUps ?? 0) > 0;

    const progress$ = this.gameService.getDailyProgressByCharacter(characterId)
      .pipe(catchError(() => of(null)));
    const history$ = this.gameService.getCharacterHistory(characterId)
      .pipe(catchError(() => of([])));
    const levelUp$ = hasPending
      ? this.gameService.getLevelUpOptions(characterId).pipe(catchError(() => of(null)))
      : of(null);

    forkJoin({ progress: progress$, history: history$, levelUp: levelUp$ })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ progress, history, levelUp }) => {
          this.dailyProgress = progress;
          this.battleHistory = history as CharacterBattleHistoryEntry[];
          this.levelUpOptions = levelUp as LevelUpOptions | null;
          this.loadingDetail = false;
        },
        error: () => {
          this.loadingDetail = false;
        }
      });
  }
}

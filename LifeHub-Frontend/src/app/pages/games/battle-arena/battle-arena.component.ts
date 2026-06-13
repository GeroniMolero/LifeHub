import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  OnDestroy,
  OnInit,
  ViewChild,
  inject,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { GameService } from '../../../services/game.service';
import { ToastService } from '../../../services/toast.service';
import { AuthService } from '../../../services/auth.service';
import { BattleSession, BattleTurn, BattleStatus, CharacterClassNames } from '../../../models/game.model';

@Component({
  selector: 'app-battle-arena',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.Default,
  imports: [CommonModule],
  templateUrl: './battle-arena.component.html',
  styleUrls: ['./battle-arena.component.scss']
})
export class BattleArenaComponent implements OnInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);
  @ViewChild('logEnd') private logEnd!: ElementRef;

  session: BattleSession | null = null;
  battleId = 0;
  currentUserId = '';
  loading = true;
  submitting = false;
  latestTurns: BattleTurn[] = [];

  readonly BattleStatus = BattleStatus;
  readonly classNames = CharacterClassNames;
  readonly actions = [
    { key: 'BasicAttack',  label: 'Ataque básico',   cost: 0,  icon: '⚔️' },
    { key: 'PowerAttack',  label: 'Ataque potente',  cost: 20, icon: '💥' },
    { key: 'Defend',       label: 'Defender',         cost: 0,  icon: '🛡️' },
    { key: 'SpecialSkill', label: 'Habilidad',        cost: 30, icon: '✨' },
  ];

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private gameService: GameService,
    private toast: ToastService,
    private authService: AuthService
  ) {}

  ngOnInit(): void {
    this.battleId = Number(this.route.snapshot.paramMap.get('id'));

    this.authService.getCurrentUser()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(user => { this.currentUserId = user?.id ?? ''; });

    this.gameService.battleState$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(s => { this.session = s; this.loading = false; });

    this.gameService.turnProcessed$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(s => {
        const prev = this.session?.turnLog?.length ?? 0;
        this.session = s;
        this.submitting = false;
        this.latestTurns = s.turnLog.slice(prev);
        this.scrollLog();
      });

    this.gameService.battleEnded$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(s => { this.session = s; this.submitting = false; });

    this.gameService.hubError$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(msg => { this.toast.error(msg); this.submitting = false; });

    this.gameService.connectToBattle(this.battleId);
  }

  ngOnDestroy(): void {
    this.gameService.disconnectFromBattle(this.battleId);
  }

  // ── Actions ───────────────────────────────────────────────────────────────

  submitAction(action: string): void {
    if (this.submitting || !this.isMyTurn) return;
    this.submitting = true;
    this.gameService.submitAction(this.battleId, action);
  }

  canAfford(cost: number): boolean {
    if (!this.session || cost === 0) return true;
    const stamina = this.userIsAttacker
      ? this.session.attackerCurrentStamina
      : this.session.defenderCurrentStamina;
    return stamina >= cost;
  }

  // ── Derived state ─────────────────────────────────────────────────────────

  get userIsAttacker(): boolean {
    return this.session?.attackerCharacter.userId === this.currentUserId;
  }

  get isMyTurn(): boolean {
    if (!this.session) return false;
    if (this.session.isBot) return true;
    const mySide = this.userIsAttacker ? 'attacker' : 'defender';
    return this.session.currentActorSide === mySide;
  }

  get isInProgress(): boolean {
    return this.session?.status === BattleStatus.InProgress;
  }

  get isCompleted(): boolean {
    return this.session?.status === BattleStatus.Completed;
  }

  get winner(): string {
    if (!this.session?.winnerCharacterId) return '';
    const wId = this.session.winnerCharacterId;
    if (this.session.attackerCharacter.id === wId) return this.session.attackerCharacter.name;
    if (this.session.defenderCharacter?.id === wId) return this.session.defenderCharacter.name;
    return 'Desconocido';
  }

  get userWon(): boolean {
    if (!this.session?.winnerCharacterId) return false;
    const wId = this.session.winnerCharacterId;
    const myChar = this.userIsAttacker ? this.session!.attackerCharacter : this.session!.defenderCharacter;
    return myChar?.id === wId;
  }

  hpPercent(current: number, character: { maxHealth: number }): number {
    return Math.max(0, Math.min(100, Math.round((current / character.maxHealth) * 100)));
  }

  staminaPercent(current: number, character: { maxStamina: number }): number {
    return Math.max(0, Math.min(100, Math.round((current / character.maxStamina) * 100)));
  }

  goToLobby(): void {
    this.router.navigate(['/games']);
  }

  private scrollLog(): void {
    setTimeout(() => {
      this.logEnd?.nativeElement.scrollIntoView({ behavior: 'smooth' });
    }, 50);
  }
}

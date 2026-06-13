import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from '../../services/auth.service';
import { User } from '../../models/auth.model';
import { LayoutHeaderAction, LayoutHeaderStateService } from '../../services/layout-header-state.service';
import { GamesHeaderStateService, GamesHeaderChipState } from '../../services/games-header-state.service';
import { CharacterClassNames } from '../../models/game.model';

@Component({
  selector: 'app-games-layout',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.Default,
  imports: [CommonModule, RouterModule],
  templateUrl: './games-layout.component.html',
  styleUrls: ['./games-layout.component.scss']
})
export class GamesLayoutComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);

  currentUser: User | null = null;
  menuOpen = false;
  headerTitle = 'Lobby';
  headerActions: LayoutHeaderAction[] = [];
  chipState: GamesHeaderChipState | null = null;

  readonly classNames = CharacterClassNames;

  constructor(
    private authService: AuthService,
    private router: Router,
    private layoutHeaderStateService: LayoutHeaderStateService,
    private gamesHeaderStateService: GamesHeaderStateService
  ) {}

  ngOnInit(): void {
    this.authService.getCurrentUser()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(user => { this.currentUser = user; });

    this.layoutHeaderStateService.headerOverride$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(override => {
        Promise.resolve().then(() => {
          this.headerTitle    = override?.title   ?? 'Lobby';
          this.headerActions  = override?.actions ?? [];
        });
      });

    this.gamesHeaderStateService.chipState$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(state => { this.chipState = state; });
  }

  onSelectCharacter(id: number): void {
    this.gamesHeaderStateService.selectCharacter(id);
  }

  onHeaderAction(action: LayoutHeaderAction): void {
    action.action?.();
    if (action.route) {
      const target = Array.isArray(action.route) ? action.route : [action.route];
      this.router.navigate(target);
    }
  }

  goToProfile(): void {
    if (this.currentUser?.id) {
      this.router.navigate(['/games/profile', this.currentUser.id]);
      this.closeMenu();
    }
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/login']);
  }

  toggleMenu(): void {
    this.menuOpen = !this.menuOpen;
  }

  closeMenu(): void {
    this.menuOpen = false;
  }
}

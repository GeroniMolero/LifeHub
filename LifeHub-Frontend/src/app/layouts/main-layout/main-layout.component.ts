import { Component, DestroyRef, OnInit, inject , ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs/operators';
import { AuthService } from '../../services/auth.service';
import { ChatService } from '../../services/chat.service';
import { User } from '../../models/auth.model';
import { CreativeSpace } from '../../models/creative-space.model';
import { Document } from '../../models/document.model';
import { LayoutHeaderAction, LayoutHeaderState, LayoutHeaderStateService } from '../../services/layout-header-state.service';
import { LayoutHeaderComponent } from './components/layout-header/layout-header.component';
import { LayoutSidebarComponent } from './components/layout-sidebar/layout-sidebar.component';

@Component({
  selector: 'app-main-layout',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.Default,
  imports: [CommonModule, RouterOutlet, LayoutHeaderComponent, LayoutSidebarComponent],
  templateUrl: './main-layout.component.html',
  styleUrls: ['./main-layout.component.scss']
})
export class MainLayoutComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);

  currentUser: User | null = null;
  chatUnreadCount = 0;
  isSidebarOpen = false;
  headerTitle = 'LifeHub';
  headerDescription = 'Panel principal';
  headerMeta: string[] = [];
  headerActions: LayoutHeaderAction[] = [];
  private routeHeaderTitle = 'LifeHub';
  private routeHeaderDescription = 'Panel principal';
  private headerOverride: LayoutHeaderState | null = null;

  constructor(
    private authService: AuthService,
    private chatService: ChatService,
    private router: Router,
    private activatedRoute: ActivatedRoute,
    private layoutHeaderStateService: LayoutHeaderStateService
  ) {}

  ngOnInit(): void {
    this.authService.getCurrentUser()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(user => { this.currentUser = user; });

    this.chatService.unreadCount$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(count => { this.chatUnreadCount = count; });

    if (this.authService.isAuthenticated()) {
      this.authService.refreshCurrentUser().subscribe({
        error: () => {
          // Si falla el refresco, se conserva el usuario cargado desde storage.
        }
      });
    }

    this.layoutHeaderStateService.headerOverride$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(override => {
        this.headerOverride = override;
        // BehaviorSubject emits synchronously during child ngOnInit, which is mid-CD cycle.
        // Deferring to microtask prevents NG0100 without causing a visible flash.
        Promise.resolve().then(() => this.applyHeaderState());
      });

    this.router.events
      .pipe(
        filter(event => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(() => this.updateHeaderFromRoute());

    this.updateHeaderFromRoute();
  }

  toggleSidebar(): void {
    this.isSidebarOpen = !this.isSidebarOpen;
  }

  closeSidebar(): void {
    this.isSidebarOpen = false;
  }

  logout(): void {
    this.authService.logout();
    this.isSidebarOpen = false;
    this.router.navigate(['/login']);
  }

  private updateHeaderFromRoute(): void {
    let route = this.activatedRoute;

    while (route.firstChild) {
      route = route.firstChild;
    }

    const data = route.snapshot.data;
    const resolvedSpace = data['space'] as CreativeSpace | undefined;
    const resolvedDocument = data['document'] as Document | undefined;

    if (resolvedSpace) {
      this.routeHeaderTitle = `${resolvedSpace.name}`;
      this.routeHeaderDescription = resolvedSpace.description?.trim() || data['headerDescription'] || 'Panel principal';
      this.applyHeaderState();
      return;
    }

    if (resolvedDocument) {
      this.routeHeaderTitle = `${resolvedDocument.title}`;
      this.routeHeaderDescription = resolvedDocument.description?.trim() || data['headerDescription'] || 'Panel principal';
      this.applyHeaderState();
      return;
    }

    this.routeHeaderTitle = data['headerTitle'] || 'LifeHub';
    this.routeHeaderDescription = data['headerDescription'] || 'Panel principal';
    this.applyHeaderState();
  }

  private applyHeaderState(): void {
    this.headerTitle = this.headerOverride?.title || this.routeHeaderTitle;
    this.headerDescription = this.headerOverride?.description || this.routeHeaderDescription;
    this.headerMeta = this.headerOverride?.meta || [];
    this.headerActions = this.headerOverride?.actions || [];
  }
}
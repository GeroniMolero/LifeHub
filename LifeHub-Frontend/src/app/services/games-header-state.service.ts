import { Injectable } from '@angular/core';
import { BehaviorSubject, Subject } from 'rxjs';
import { GameCharacter } from '../models/game.model';

export interface GamesHeaderChipState {
  characters: GameCharacter[];
  selectedCharacterId: number | null;
  canCreateMore: boolean;
}

@Injectable({ providedIn: 'root' })
export class GamesHeaderStateService {
  private readonly state$ = new BehaviorSubject<GamesHeaderChipState | null>(null);
  readonly chipState$ = this.state$.asObservable();

  private readonly select$ = new Subject<number>();
  readonly characterSelected$ = this.select$.asObservable();

  setCharacters(chars: GameCharacter[], selectedId: number | null, canCreateMore: boolean): void {
    this.state$.next({ characters: chars, selectedCharacterId: selectedId, canCreateMore });
  }

  updateSelectedId(id: number | null): void {
    const cur = this.state$.value;
    if (cur) this.state$.next({ ...cur, selectedCharacterId: id });
  }

  clear(): void {
    this.state$.next(null);
  }

  selectCharacter(id: number): void {
    this.select$.next(id);
  }
}

import { Injectable, OnDestroy } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Subject } from 'rxjs';
import * as signalR from '@microsoft/signalr';
import { API_BASE_URL, HUB_BASE_URL } from '../config/api.config';
import {
  BattleSession,
  CharacterBattleHistoryEntry,
  CharacterTestQuestion,
  DailyProgress,
  GameCharacter,
  LevelUpOptions,
} from '../models/game.model';

@Injectable({ providedIn: 'root' })
export class GameService implements OnDestroy {
  private hub: signalR.HubConnection | null = null;

  battleState$      = new Subject<BattleSession>();
  turnProcessed$    = new Subject<BattleSession>();
  battleEnded$      = new Subject<BattleSession>();
  challengeAccepted$ = new Subject<BattleSession>();
  hubError$         = new Subject<string>();

  constructor(private http: HttpClient) {}

  // ── SignalR ───────────────────────────────────────────────────────────────

  connectToBattle(battleId: number): void {
    if (this.hub) return;

    this.hub = new signalR.HubConnectionBuilder()
      .withUrl(`${HUB_BASE_URL}/hubs/battle`, { withCredentials: true })
      .withAutomaticReconnect()
      .build();

    this.hub.on('BattleState',       (s: BattleSession) => this.battleState$.next(s));
    this.hub.on('TurnProcessed',     (s: BattleSession) => this.turnProcessed$.next(s));
    this.hub.on('BattleEnded',       (s: BattleSession) => this.battleEnded$.next(s));
    this.hub.on('ChallengeAccepted', (s: BattleSession) => this.challengeAccepted$.next(s));
    this.hub.on('Error',             (msg: string)      => this.hubError$.next(msg));

    this.hub.start()
      .then(() => this.hub!.invoke('JoinBattle', battleId))
      .catch(err => console.error('BattleHub:', err));
  }

  disconnectFromBattle(battleId: number): void {
    if (!this.hub) return;
    this.hub.invoke('LeaveBattle', battleId).catch(() => {});
    this.hub.stop();
    this.hub = null;
  }

  submitAction(battleId: number, action: string): void {
    this.hub?.invoke('SubmitAction', { battleSessionId: battleId, action })
      .catch(err => console.error('SubmitAction:', err));
  }

  // ── HTTP ─────────────────────────────────────────────────────────────────

  getCharacters() {
    return this.http.get<GameCharacter[]>(`${API_BASE_URL}/characters`);
  }

  getCharacter(id: number) {
    return this.http.get<GameCharacter>(`${API_BASE_URL}/characters/${id}`);
  }

  createCharacter(name: string, answers: number[]) {
    return this.http.post<GameCharacter>(`${API_BASE_URL}/characters`, { name, answers });
  }

  deleteCharacter(id: number) {
    return this.http.delete<void>(`${API_BASE_URL}/characters/${id}`);
  }

  getTestQuestions() {
    return this.http.get<CharacterTestQuestion[]>(`${API_BASE_URL}/characters/test-questions`);
  }

  getDailyProgressByCharacter(characterId: number) {
    return this.http.get<DailyProgress>(`${API_BASE_URL}/characters/${characterId}/daily-progress`);
  }

  getLevelUpOptions(characterId: number) {
    return this.http.get<LevelUpOptions>(`${API_BASE_URL}/characters/${characterId}/level-up-options`);
  }

  applyLevelUp(characterId: number, statKey: string) {
    return this.http.post<GameCharacter>(`${API_BASE_URL}/characters/${characterId}/level-up`, { statKey });
  }

  getCharacterHistory(characterId: number) {
    return this.http.get<CharacterBattleHistoryEntry[]>(`${API_BASE_URL}/characters/${characterId}/history`);
  }

  startBotBattle(characterId: number, difficulty: number) {
    return this.http.post<BattleSession>(`${API_BASE_URL}/battles/bot`, { characterId, difficulty });
  }

  challengePlayer(attackerCharacterId: number, defenderCharacterId: number) {
    return this.http.post<BattleSession>(`${API_BASE_URL}/battles/challenge`, {
      attackerCharacterId,
      defenderCharacterId,
    });
  }

  getBattle(id: number) {
    return this.http.get<BattleSession>(`${API_BASE_URL}/battles/${id}`);
  }

  getBattleHistory(page = 1, pageSize = 10) {
    return this.http.get<BattleSession[]>(
      `${API_BASE_URL}/battles/history?page=${page}&pageSize=${pageSize}`
    );
  }

  submitActionHttp(battleId: number, action: string) {
    return this.http.post<{ session: BattleSession; battleEnded: boolean }>(
      `${API_BASE_URL}/battles/action`,
      { battleSessionId: battleId, action }
    );
  }

  ngOnDestroy(): void {
    this.hub?.stop();
  }
}

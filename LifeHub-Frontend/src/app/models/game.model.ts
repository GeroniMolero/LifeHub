export interface GameCharacter {
  id: number;
  userId: string;
  name: string;
  class: number;
  className: string;
  level: number;
  experience: number;
  experienceToNextLevel: number;
  pendingLevelUps: number;
  strength: number;
  intelligence: number;
  speed: number;
  vitality: number;
  endurance: number;
  maxHealth: number;
  maxStamina: number;
  createdAt: string;
}

export interface BattleTurn {
  turnNumber: number;
  actorSide: string;
  action: string;
  damageDealt: number;
  attackerHpAfter: number;
  defenderHpAfter: number;
  dodged: boolean;
  description: string;
}

export interface BattleSession {
  id: number;
  attackerCharacter: GameCharacter;
  defenderCharacter: GameCharacter | null;
  isBot: boolean;
  botDifficulty: number;
  status: number;
  currentTurn: number;
  attackerCurrentHp: number;
  defenderCurrentHp: number;
  attackerCurrentStamina: number;
  defenderCurrentStamina: number;
  attackerDefending: boolean;
  defenderDefending: boolean;
  currentActorSide: string;
  winnerCharacterId: number | null;
  rewardsGranted: boolean;
  isRanked: boolean;
  turnLog: BattleTurn[];
  startedAt: string;
  completedAt: string | null;
}

export interface DailyProgress {
  rankedBattlesPlayed: number;
  maxRankedBattles: number;
  hasRewardsAvailable: boolean;
}

export interface CharacterBattleHistoryEntry {
  id: number;
  opponentName: string;
  won: boolean;
  isBot: boolean;
  botDifficulty: number;
  playedAt: string;
}

export interface LevelUpOption {
  statKey: string;
  label: string;
  amount: number;
}

export interface LevelUpOptions {
  option1: LevelUpOption;
  option2: LevelUpOption;
  pendingLevelUps: number;
}

export interface CharacterTestQuestion {
  index: number;
  text: string;
  options: CharacterTestOption[];
}

export interface CharacterTestOption {
  index: number;
  text: string;
}

export const BattleStatus = {
  WaitingForOpponent: 0,
  InProgress: 1,
  Completed: 2,
  Abandoned: 3,
} as const;

export const CharacterClassNames: Record<number, string> = {
  0: 'Guerrero',
  1: 'Mago',
  2: 'Pícaro',
  3: 'Tanque',
  4: 'Monje',
};

export const BotDifficultyNames: Record<number, string> = {
  0: 'Fácil',
  1: 'Medio',
  2: 'Difícil',
};

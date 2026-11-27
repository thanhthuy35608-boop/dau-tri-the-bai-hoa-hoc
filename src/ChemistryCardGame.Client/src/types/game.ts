export type CardCategory = 'Element' | 'Compound' | 'Spell' | 'Trap' | 'Balance' | 'Challenge';
export type CardPosition = 'Attack' | 'Defense' | 'FaceDown' | 'FaceUp';
export type TurnPhase = 'Draw' | 'Action' | 'Battle' | 'Ended';
export type MatchMode = 'QuickMatch' | 'PrivateRoom' | 'PracticeAiEasy' | 'PracticeAiHard';
export type MatchStatus = 'Preparing' | 'Playing' | 'Completed' | 'Cancelled';
export type MatchEndReason = 'LifePointsZero' | 'DeckOut' | 'TimeLimitReached' | 'Forfeit' | 'DisconnectTimeout';
export type RoomStatus = 'Waiting' | 'Ready' | 'Playing' | 'Completed' | 'Closed';

export interface AudioSettings {
  bgmEnabled: boolean;
  sfxEnabled: boolean;
  bgmVolume: number;
  sfxVolume: number;
}

export interface PlayerProfile {
  playerId: string;
  username: string;
  displayName: string;
  avatarKey: string;
  rating: number;
  rankTier: string;
  totalMatches: number;
  wins: number;
  losses: number;
  draws: number;
  presence: string;
  audioSettings: AudioSettings;
}

export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  profile: PlayerProfile;
}

export interface CardData {
  id: string;
  originalCode: number;
  figmaPrimaryCode: string;
  figmaCopyCodes: string[];
  deckArea: 'MainDeck' | 'ExtraDeck';
  category: CardCategory;
  groupLabel: string;
  name: string;
  symbol: string;
  atk: number;
  def: number;
  standardQuantity: number;
  isStandard: boolean;
  statusLabel: string;
  borderTier: 'I' | 'II' | 'III';
  effectText: string;
  chemistryKnowledge: string;
  topic: string;
  scientificNote: string;
  formula?: Record<string, number> | null;
  requiresHeating: boolean;
  questionId?: string | null;
  artworkPath: string;
}

export interface StandardDeckConfig {
  deckId: string;
  deckName: string;
  mainDeckCount: number;
  extraDeckCount: number;
}

export interface RoomParticipant {
  playerId: string;
  displayName: string;
  avatarKey: string;
  rankTier: string;
  rating: number;
  isReady: boolean;
  isConnected: boolean;
  isAi: boolean;
}

export interface RoomDto {
  roomId: string;
  roomCode: string;
  hostPlayerId: string;
  status: RoomStatus;
  mode: MatchMode;
  createdAtUtc: string;
  expiresAtUtc: string;
  matchId?: string | null;
  participants: RoomParticipant[];
}

export interface CardInstanceView {
  instanceId: string;
  cardId: string;
  originalCode: number;
  name: string;
  symbol: string;
  category: CardCategory;
  baseAtk: number;
  baseDef: number;
  effectiveAtk: number;
  effectiveDef: number;
  position: CardPosition;
  isRevealed: boolean;
  hasAttackedThisTurn: boolean;
  hasChangedPositionThisTurn: boolean;
  cannotAttackNextTurn: boolean;
  protectedFromHeating: boolean;
  protectedFromAcid: boolean;
  artworkPath: string;
  borderTier: string;
  activeModifierLabels: string[];
}

export interface PlayerMatchView {
  playerId: string;
  displayName: string;
  avatarKey: string;
  rankTier: string;
  rating: number;
  lifePoints: number;
  maxLifePoints: number;
  mainDeckCount: number;
  handCount: number;
  hand: CardInstanceView[];
  monsterSlots: (CardInstanceView | null)[];
  spellTrapSlots: (CardInstanceView | null)[];
  graveyard: CardInstanceView[];
  extraDeckRemaining: Record<string, number>;
  extraDeckTotalCount: number;
  elementsPlacedThisTurn: number;
  spellsActivatedThisTurn: number;
  challengesUsedThisTurn: number;
  challengesUsedInMatch: number;
  heatingUnlockedThisTurn: boolean;
  isConnected: boolean;
}

export interface ActiveChallengeView {
  challengeInstanceId: string;
  ownerPlayerId: string;
  questionId: string;
  cardName: string;
  prompt: string;
  shuffledOptions: string[];
  expiresAtUtc: string;
  isAnswered: boolean;
  wasCorrect?: boolean | null;
  correctOptionIndex?: number | null;
  explanation?: string | null;
}

export interface ActionLogEntry {
  sequence: number;
  turnNumber: number;
  actorPlayerId: string;
  actionSummary: string;
  timestampUtc: string;
  lpAfterA?: number | null;
  lpAfterB?: number | null;
}

export interface MatchView {
  matchId: string;
  roomId?: string | null;
  roomCode?: string | null;
  mode: MatchMode;
  status: MatchStatus;
  endReason?: MatchEndReason | null;
  winnerPlayerId?: string | null;
  firstPlayerId: string;
  activePlayerId: string;
  currentPhase: TurnPhase;
  turnNumber: number;
  version: number;
  serverUtcNow: string;
  matchDeadlineUtc: string;
  turnDeadlineUtc: string;
  self: PlayerMatchView;
  opponent: PlayerMatchView;
  activeChallenge?: ActiveChallengeView | null;
  recentLogs: ActionLogEntry[];
}

export type MatchActionType =
  | 'PlaceElement'
  | 'ChangePosition'
  | 'SynthesizeCompound'
  | 'ActivateSpell'
  | 'SetTrap'
  | 'ActivateChallenge'
  | 'AnswerChallenge'
  | 'Attack'
  | 'AdvanceToBattle'
  | 'EndTurn'
  | 'ActivateBoardEffect'
  | 'Forfeit';

export interface ActionRequest {
  actionId: string;
  matchId: string;
  actionType: MatchActionType;
  primaryCardInstanceId?: string;
  targetCardInstanceId?: string;
  targetSlotIndex?: number;
  desiredPosition?: CardPosition;
  targetCompoundCardId?: string;
  ingredientInstanceIds?: string[];
  balanceInstanceId?: string;
  selectedAnswerIndex?: number;
}

export interface ActionExecutionResult {
  succeeded: boolean;
  message: string;
  errorCode?: string | null;
  updatedView?: MatchView | null;
}

export interface MatchHistorySummary {
  matchId: string;
  mode: MatchMode;
  roomCode?: string | null;
  playerAName: string;
  playerBName: string;
  winnerPlayerId?: string | null;
  winnerName: string;
  endReason: MatchEndReason;
  finalLpA: number;
  finalLpB: number;
  totalTurns: number;
  startedAtUtc: string;
  endedAtUtc: string;
}

export interface MatchHistoryDetail {
  summary: MatchHistorySummary;
  actionLogs: ActionLogEntry[];
}

export interface LeaderboardEntry {
  rankPosition: number;
  playerId: string;
  displayName: string;
  avatarKey: string;
  rankTier: string;
  rating: number;
  wins: number;
  totalMatches: number;
}

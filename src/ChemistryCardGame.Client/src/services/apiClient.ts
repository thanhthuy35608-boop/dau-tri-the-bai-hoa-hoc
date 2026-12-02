import type {
  ActionLogEntryDto,
  AudioSettingsDto,
  AuthResponseDto,
  CardDefinitionDto,
  CommandRequestDto,
  KnowledgeTopicDto,
  LeaderboardEntryDto,
  MatchHistoryEntryDto,
  MatchSnapshotDto,
  MatchmakingStatusDto,
  PlayerProfileDto,
  RoomSnapshotDto,
  SavedMatchSummaryDto,
  StandardDeckDto,
} from '../types/api';

const TOKEN_KEY = 'hhct_nhom2_token';
const PROFILE_KEY = 'hhct_nhom2_profile';

export class ApiError extends Error {
  errorCode: string;
  status: number;
  constructor(status: number, errorCode: string, message: string) {
    super(message);
    this.status = status;
    this.errorCode = errorCode;
  }
}

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_KEY);
}

export function getStoredProfile(): PlayerProfileDto | null {
  const raw = localStorage.getItem(PROFILE_KEY);
  if (!raw) return null;
  try {
    return JSON.parse(raw) as PlayerProfileDto;
  } catch {
    return null;
  }
}

export function saveAuthSession(auth: AuthResponseDto): void {
  localStorage.setItem(TOKEN_KEY, auth.token);
  localStorage.setItem(PROFILE_KEY, JSON.stringify(auth.profile));
}

export function saveStoredProfile(profile: PlayerProfileDto): void {
  localStorage.setItem(PROFILE_KEY, JSON.stringify(profile));
}

export function clearAuthSession(): void {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(PROFILE_KEY);
}

async function request<T>(url: string, init: RequestInit = {}): Promise<T> {
  const token = getStoredToken();
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(init.headers as Record<string, string> | undefined),
  };
  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  const res = await fetch(url, { ...init, headers });
  if (res.status === 204) {
    return undefined as T;
  }

  const text = await res.text();
  let data: unknown = null;
  try {
    data = text ? JSON.parse(text) : null;
  } catch {
    data = null;
  }

  if (!res.ok) {
    const errObj = data as { errorCode?: string; message?: string } | null;
    if (res.status === 401) {
      clearAuthSession();
    }
    throw new ApiError(
      res.status,
      errObj?.errorCode || 'HTTP_ERROR',
      errObj?.message || `Yêu cầu thất bại (HTTP ${res.status}).`
    );
  }

  return data as T;
}

export const api = {
  register: (username: string, password: string, displayName: string, avatarKey = 'avatar-player') =>
    request<AuthResponseDto>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({ username, password, displayName, avatarKey }),
    }),

  login: (username: string, password: string) =>
    request<AuthResponseDto>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password }),
    }),

  getProfile: () => request<PlayerProfileDto>('/api/profile/me'),

  updateProfile: (displayName: string, avatarKey: string) =>
    request<PlayerProfileDto>('/api/profile/me', {
      method: 'PUT',
      body: JSON.stringify({ displayName, avatarKey }),
    }),

  updateAudio: (settings: AudioSettingsDto) =>
    request<PlayerProfileDto>('/api/profile/audio', {
      method: 'PUT',
      body: JSON.stringify(settings),
    }),

  getLeaderboard: (limit = 50) => request<LeaderboardEntryDto[]>(`/api/leaderboard?limit=${limit}`),

  getCards: (params?: { category?: string; standardOnly?: boolean; search?: string }) => {
    const qs = new URLSearchParams();
    if (params?.category) qs.set('category', params.category);
    if (params?.standardOnly) qs.set('standardOnly', 'true');
    if (params?.search) qs.set('search', params.search);
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<CardDefinitionDto[]>(`/api/catalog/cards${suffix}`);
  },

  getStandardDeck: () => request<StandardDeckDto>('/api/catalog/standard-deck'),
  getKnowledge: () => request<KnowledgeTopicDto[]>('/api/catalog/knowledge'),

  createRoom: () => request<RoomSnapshotDto>('/api/rooms', { method: 'POST' }),
  joinRoom: (code: string) => request<RoomSnapshotDto>(`/api/rooms/${encodeURIComponent(code)}/join`, { method: 'POST' }),
  getRoom: (code: string) => request<RoomSnapshotDto>(`/api/rooms/${encodeURIComponent(code)}`),
  setRoomReady: (code: string, isReady: boolean) =>
    request<RoomSnapshotDto>(`/api/rooms/${encodeURIComponent(code)}/ready`, {
      method: 'POST',
      body: JSON.stringify({ isReady }),
    }),
  leaveRoom: (code: string) => request<RoomSnapshotDto | null>(`/api/rooms/${encodeURIComponent(code)}/leave`, { method: 'POST' }),

  joinQueue: () => request<MatchmakingStatusDto>('/api/matchmaking/join', { method: 'POST' }),
  cancelQueue: () => request<MatchmakingStatusDto>('/api/matchmaking/cancel', { method: 'POST' }),
  getQueueStatus: () => request<MatchmakingStatusDto>('/api/matchmaking/status'),

  startPracticeAi: (difficulty: 'Easy' | 'Hard') =>
    request<MatchSnapshotDto>('/api/matches/practice', {
      method: 'POST',
      body: JSON.stringify({ difficulty }),
    }),

  getMatchSnapshot: (matchId: string) => request<MatchSnapshotDto>(`/api/matches/${matchId}`),

  submitCommand: (matchId: string, command: CommandRequestDto) =>
    request<MatchSnapshotDto>(`/api/matches/${matchId}/commands`, {
      method: 'POST',
      body: JSON.stringify({ ...command, actionId: command.actionId || crypto.randomUUID() }),
    }),

  setPause: (matchId: string, paused: boolean) =>
    request<MatchSnapshotDto>(`/api/matches/${matchId}/pause`, {
      method: 'POST',
      body: JSON.stringify({ paused }),
    }),

  rematch: (matchId: string) =>
    request<MatchSnapshotDto>(`/api/matches/${matchId}/rematch`, { method: 'POST' }),

  saveMatch: (matchId: string, saveName?: string) =>
    request<SavedMatchSummaryDto>(`/api/matches/${matchId}/save`, {
      method: 'POST',
      body: JSON.stringify({ saveName }),
    }),

  listSaves: () => request<SavedMatchSummaryDto[]>('/api/saves'),
  loadSave: (saveId: string) => request<MatchSnapshotDto>(`/api/saves/${saveId}/load`, { method: 'POST' }),
  deleteSave: (saveId: string) => request<void>(`/api/saves/${saveId}`, { method: 'DELETE' }),

  getHistory: () => request<MatchHistoryEntryDto[]>('/api/history'),
  getHistoryDetail: (matchId: string) =>
    request<{ entry: MatchHistoryEntryDto; logs: ActionLogEntryDto[] }>(`/api/history/${matchId}`),
};

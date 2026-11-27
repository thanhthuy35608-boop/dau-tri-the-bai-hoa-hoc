import * as signalR from '@microsoft/signalr';
import type {
  ActionExecutionResult,
  ActionRequest,
  AudioSettings,
  AuthResponse,
  CardData,
  LeaderboardEntry,
  MatchHistoryDetail,
  MatchHistorySummary,
  MatchMode,
  MatchView,
  PlayerProfile,
  RoomDto,
  StandardDeckConfig,
} from '../types/game';

const TOKEN_KEY = 'chem_card_auth_token_v22';
const API_BASE = import.meta.env.VITE_API_BASE_URL ?? '';
const HUB_URL = import.meta.env.VITE_HUB_URL ?? '/hubs/match';

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_KEY);
}

export function setStoredToken(token: string | null): void {
  if (token) localStorage.setItem(TOKEN_KEY, token);
  else localStorage.removeItem(TOKEN_KEY);
}

async function apiFetch<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = getStoredToken();
  const headers = new Headers(init.headers);
  if (!headers.has('Content-Type') && init.body) {
    headers.set('Content-Type', 'application/json');
  }
  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  const resp = await fetch(`${API_BASE}${path}`, { ...init, headers });
  if (!resp.ok) {
    let message = `Lỗi máy chủ (${resp.status})`;
    try {
      const err = (await resp.json()) as { message?: string };
      if (err?.message) message = err.message;
    } catch {
      // fallback to status message
    }
    throw new Error(message);
  }
  return (await resp.json()) as T;
}

export const api = {
  register: (username: string, password: string, displayName: string, avatarKey = 'avatar-player') =>
    apiFetch<AuthResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({ username, password, displayName, avatarKey }),
    }),

  login: (username: string, password: string) =>
    apiFetch<AuthResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password }),
    }),

  getMe: () => apiFetch<PlayerProfile>('/api/auth/me'),
  updateProfile: (displayName: string, avatarKey: string) =>
    apiFetch<PlayerProfile>('/api/auth/profile', {
      method: 'PUT',
      body: JSON.stringify({ displayName, avatarKey }),
    }),
  updateAudio: (settings: AudioSettings) =>
    apiFetch<PlayerProfile>('/api/auth/audio', {
      method: 'PUT',
      body: JSON.stringify(settings),
    }),
  getLeaderboard: () => apiFetch<LeaderboardEntry[]>('/api/auth/leaderboard'),

  getCardCatalog: () => apiFetch<CardData[]>('/api/decks/catalog'),
  getStandardDeck: () => apiFetch<StandardDeckConfig>('/api/decks/standard'),

  createRoom: () => apiFetch<RoomDto>('/api/rooms/create', { method: 'POST' }),
  joinRoom: (roomCode: string) =>
    apiFetch<RoomDto>('/api/rooms/join', { method: 'POST', body: JSON.stringify({ roomCode }) }),
  setReady: (roomId: string, isReady: boolean) =>
    apiFetch<RoomDto>('/api/rooms/ready', { method: 'POST', body: JSON.stringify({ roomId, isReady }) }),
  leaveRoom: (roomId: string) =>
    apiFetch<{ ok: boolean }>('/api/rooms/leave', { method: 'POST', body: JSON.stringify({ roomId }) }),
  getCurrentRoom: () => apiFetch<RoomDto | null>('/api/rooms/current'),
  enqueueQuickMatch: () => apiFetch<{ ticketId: string; status: string }>('/api/rooms/quick-match', { method: 'POST' }),
  cancelQuickMatch: () => apiFetch<{ ok: boolean }>('/api/rooms/quick-match/cancel', { method: 'POST' }),
  startPracticeAi: (mode: MatchMode) =>
    apiFetch<MatchView>('/api/rooms/practice-ai', { method: 'POST', body: JSON.stringify({ mode }) }),

  getActiveMatch: () => apiFetch<MatchView | null>('/api/matches/active'),
  getMatchView: (matchId: string) => apiFetch<MatchView>(`/api/matches/${matchId}`),
  executeAction: (matchId: string, req: ActionRequest) =>
    apiFetch<ActionExecutionResult>(`/api/matches/${matchId}/action`, {
      method: 'POST',
      body: JSON.stringify(req),
    }),
  rematch: (matchId: string) => apiFetch<MatchView>(`/api/matches/${matchId}/rematch`, { method: 'POST' }),
  saveSnapshot: (matchId: string) => apiFetch<unknown>(`/api/matches/${matchId}/save`, { method: 'POST' }),
  loadSnapshot: (saveKey: string) => apiFetch<MatchView>(`/api/matches/load/${saveKey}`, { method: 'POST' }),
  getHistory: () => apiFetch<MatchHistorySummary[]>('/api/matches/history'),
  getHistoryDetail: (matchId: string) => apiFetch<MatchHistoryDetail>(`/api/matches/history/${matchId}`),
};

export function createMatchHubConnection(): signalR.HubConnection {
  return new signalR.HubConnectionBuilder()
    .withUrl(HUB_URL, {
      accessTokenFactory: () => getStoredToken() ?? '',
    })
    .withAutomaticReconnect()
    .build();
}

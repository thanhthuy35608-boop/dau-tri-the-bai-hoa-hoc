import { useCallback, useEffect, useState } from 'react';
import { api, createMatchHubConnection, getStoredToken, setStoredToken } from './services/apiClient';
import { audioManager } from './services/audioManager';
import { AuthPage } from './pages/AuthPage';
import { BattleArenaPage } from './pages/BattleArenaPage';
import { DeckLibraryPage } from './pages/DeckLibraryPage';
import {
  HistoryLeaderboardPage,
  MainMenuPage,
  PrivateRoomPage,
  ProfilePage,
  QuickMatchPage,
  SettingsGuidePage,
} from './pages/LobbyAndMenuPages';
import type { CardData, MatchMode, MatchView, PlayerProfile, RoomDto } from './types/game';

type RouteKey = 'menu' | 'profile' | 'quick-match' | 'private-room' | 'decks' | 'history' | 'settings' | 'battle';

export function App() {
  const [profile, setProfile] = useState<PlayerProfile | null>(null);
  const [loadingAuth, setLoadingAuth] = useState(true);
  const [route, setRoute] = useState<RouteKey>('menu');
  const [catalog, setCatalog] = useState<CardData[]>([]);
  const [standardConfirmed, setStandardConfirmed] = useState(true);
  const [currentRoom, setCurrentRoom] = useState<RoomDto | null>(null);
  const [activeMatch, setActiveMatch] = useState<MatchView | null>(null);
  const [busy, setBusy] = useState(false);

  const bootstrapSession = useCallback(async () => {
    const token = getStoredToken();
    if (!token) {
      setLoadingAuth(false);
      return;
    }
    try {
      const [me, cards, room, match] = await Promise.all([
        api.getMe(),
        api.getCardCatalog(),
        api.getCurrentRoom().catch(() => null),
        api.getActiveMatch().catch(() => null),
      ]);
      setProfile(me);
      audioManager.updateSettings(me.audioSettings);
      setCatalog(cards);
      setCurrentRoom(room);
      if (match) {
        setActiveMatch(match);
        setRoute('battle');
      }
    } catch {
      setStoredToken(null);
    } finally {
      setLoadingAuth(false);
    }
  }, []);

  useEffect(() => {
    void bootstrapSession();
  }, [bootstrapSession]);

  // SignalR real-time subscription
  useEffect(() => {
    if (!profile) return;
    const hub = createMatchHubConnection();

    hub.on('RoomUpdated', (room: RoomDto) => {
      setCurrentRoom(room);
      if (room.status === 'Playing' && room.matchId) {
        void api.getMatchView(room.matchId).then((m) => {
          setActiveMatch(m);
          setRoute('battle');
        });
      }
    });

    hub.on('MatchFound', (room: RoomDto) => {
      setCurrentRoom(room);
      if (room.matchId) {
        void api.getMatchView(room.matchId).then((m) => {
          setActiveMatch(m);
          setRoute('battle');
        });
      }
    });

    hub.on('MatchUpdated', (view: MatchView) => {
      setActiveMatch(view);
      if (view.status === 'Completed') {
        audioManager.playSfx(view.winnerPlayerId === view.self.playerId ? 'win' : 'lose');
      }
    });

    void hub.start().then(() => {
      if (currentRoom?.roomId) void hub.invoke('JoinRoomChannel', currentRoom.roomId);
      if (activeMatch?.matchId) void hub.invoke('JoinMatchChannel', activeMatch.matchId);
    }).catch(() => {});

    return () => {
      void hub.stop();
    };
  }, [profile?.playerId, currentRoom?.roomId, activeMatch?.matchId]);

  const handleAuthenticated = async (loggedProfile: PlayerProfile) => {
    setProfile(loggedProfile);
    const cards = await api.getCardCatalog();
    setCatalog(cards);
    setRoute('menu');
  };

  const handleStartAi = async (mode: MatchMode) => {
    setBusy(true);
    try {
      const view = await api.startPracticeAi(mode);
      setActiveMatch(view);
      setRoute('battle');
    } finally {
      setBusy(false);
    }
  };

  if (loadingAuth) {
    return (
      <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', color: '#48c8fa', fontWeight: 800 }}>
        Đang kết nối Phòng thí nghiệm Hóa Học Chiến Thuật...
      </div>
    );
  }

  if (!profile) {
    return <AuthPage onAuthenticated={(p) => void handleAuthenticated(p)} />;
  }

  return (
    <div>
      <header className="app-topbar">
        <div className="brand-badge">
          <span>⚛ HÓA HỌC CHIẾN THUẬT</span>
          <span style={{ fontSize: '0.72rem', color: '#facc15', fontWeight: 700 }}>V2.2 · 1V1</span>
        </div>

        <nav className="nav-links" aria-label="Điều hướng chính">
          <button type="button" className={`nav-pill ${route === 'menu' ? 'active' : ''}`} onClick={() => setRoute('menu')}>
            Trang chủ
          </button>
          <button type="button" className={`nav-pill ${route === 'decks' ? 'active' : ''}`} onClick={() => setRoute('decks')}>
            Bộ bài chuẩn (40/20)
          </button>
          <button type="button" className={`nav-pill ${route === 'history' ? 'active' : ''}`} onClick={() => setRoute('history')}>
            Lịch sử &amp; BXH
          </button>
          <button type="button" className={`nav-pill ${route === 'profile' ? 'active' : ''}`} onClick={() => setRoute('profile')}>
            Hồ sơ
          </button>
          <button type="button" className={`nav-pill ${route === 'settings' ? 'active' : ''}`} onClick={() => setRoute('settings')}>
            Cài đặt &amp; Luật
          </button>
          {activeMatch && (
            <button type="button" className={`nav-pill ${route === 'battle' ? 'active' : ''}`} onClick={() => setRoute('battle')}>
              Trận đang đấu
            </button>
          )}
          <button
            type="button"
            className="nav-pill"
            onClick={() => {
              setStoredToken(null);
              setProfile(null);
              setActiveMatch(null);
              setCurrentRoom(null);
            }}
          >
            Đăng xuất
          </button>
        </nav>
      </header>

      {route === 'menu' && (
        <MainMenuPage
          profile={profile}
          onNavigate={(r) => setRoute(r as RouteKey)}
          onStartAi={(m) => void handleStartAi(m)}
          busy={busy}
        />
      )}

      {route === 'profile' && (
        <ProfilePage
          profile={profile}
          onProfileUpdated={setProfile}
          onLoadSnapshot={async (saveKey) => {
            const loaded = await api.loadSnapshot(saveKey);
            setActiveMatch(loaded);
            setRoute('battle');
          }}
        />
      )}

      {route === 'quick-match' && (
        <QuickMatchPage
          onCancelBack={() => setRoute('menu')}
          onMatchFound={(room, match) => {
            setCurrentRoom(room);
            if (match) {
              setActiveMatch(match);
              setRoute('battle');
            }
          }}
        />
      )}

      {route === 'private-room' && (
        <PrivateRoomPage
          currentRoom={currentRoom}
          selfPlayerId={profile.playerId}
          onRoomUpdated={setCurrentRoom}
          onMatchStarted={async (matchId) => {
            const view = await api.getMatchView(matchId);
            setActiveMatch(view);
            setRoute('battle');
          }}
          onBackMenu={() => setRoute('menu')}
        />
      )}

      {route === 'decks' && (
        <DeckLibraryPage
          catalog={catalog}
          standardConfirmed={standardConfirmed}
          onConfirmStandardDeck={() => setStandardConfirmed(true)}
        />
      )}

      {route === 'history' && <HistoryLeaderboardPage />}

      {route === 'settings' && <SettingsGuidePage onProfileUpdated={setProfile} />}

      {route === 'battle' && activeMatch && (
        <BattleArenaPage
          initialMatch={activeMatch}
          catalog={catalog}
          onMatchReplaced={setActiveMatch}
          onExitToMenu={() => {
            setActiveMatch(null);
            setCurrentRoom(null);
            setRoute('menu');
          }}
        />
      )}
    </div>
  );
}

import { useEffect, useState, type FormEvent } from 'react';
import { api } from '../services/apiClient';
import { audioManager } from '../services/audioManager';
import type {
  AudioSettings,
  LeaderboardEntry,
  MatchHistoryDetail,
  MatchHistorySummary,
  MatchMode,
  MatchView,
  PlayerProfile,
  RoomDto,
} from '../types/game';

interface MainMenuPageProps {
  profile: PlayerProfile;
  onNavigate: (route: string) => void;
  onStartAi: (mode: MatchMode) => void;
  busy: boolean;
}

export function MainMenuPage({ profile, onNavigate, onStartAi, busy }: MainMenuPageProps) {
  return (
    <div style={{ maxWidth: 1120, margin: '0 auto', padding: '24px 20px' }}>
      <div className="lab-panel" style={{ padding: 24, marginBottom: 20, display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: 16 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 14 }}>
          <img
            src={profile.avatarKey === 'avatar-opp' ? '/ui/avatar-opp.png' : '/ui/avatar-player.png'}
            alt={profile.displayName}
            className="player-avatar"
            style={{ width: 64, height: 64 }}
          />
          <div>
            <div style={{ fontSize: '0.82rem', color: '#48c8fa', fontWeight: 800 }}>NHÀ GIẢ KIM PHÒNG LAB</div>
            <h1 style={{ margin: '2px 0', fontSize: '1.5rem', fontWeight: 900 }}>{profile.displayName}</h1>
            <div style={{ fontSize: '0.9rem', color: '#facc15', fontWeight: 700 }}>
              ★ {profile.rankTier} ({profile.rating} điểm) · {profile.wins}T / {profile.losses}B / {profile.draws}H
            </div>
          </div>
        </div>
        <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
          <button type="button" className="btn btn-ghost" onClick={() => onNavigate('profile')}>
            Hồ sơ &amp; Thành tích
          </button>
          <button type="button" className="btn btn-ghost" onClick={() => onNavigate('settings')}>
            Cài đặt &amp; Luật chơi
          </button>
        </div>
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))', gap: 16 }}>
        <div className="lab-panel" style={{ padding: 20 }}>
          <h2 style={{ marginTop: 0, color: '#48c8fa' }}>Đấu Nhanh 1v1 Online</h2>
          <p style={{ color: '#93b4d8', fontSize: '0.9rem', minHeight: 44 }}>
            Ghép đối thủ tự động theo cấp bậc. Hai người dùng chung Bộ bài chuẩn 40 Main + 20 Extra.
          </p>
          <button type="button" className="btn btn-primary" style={{ width: '100%' }} onClick={() => onNavigate('quick-match')}>
            Tìm trận nhanh
          </button>
        </div>

        <div className="lab-panel" style={{ padding: 20 }}>
          <h2 style={{ marginTop: 0, color: '#c084fc' }}>Phòng Riêng Có Mã</h2>
          <p style={{ color: '#93b4d8', fontSize: '0.9rem', minHeight: 44 }}>
            Tạo mã phòng 6 ký tự mời bạn cùng lớp hoặc nhập mã để vào đấu trực tiếp.
          </p>
          <button type="button" className="btn btn-purple" style={{ width: '100%' }} onClick={() => onNavigate('private-room')}>
            Tạo / Nhập mã phòng
          </button>
        </div>

        <div className="lab-panel" style={{ padding: 20 }}>
          <h2 style={{ marginTop: 0, color: '#fbbf24' }}>Luyện Tập Với AI</h2>
          <p style={{ color: '#93b4d8', fontSize: '0.9rem', minHeight: 44 }}>
            Thử nghiệm chiến thuật tổng hợp hợp chất và câu hỏi hóa học cùng Bot Dễ hoặc Khó.
          </p>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8 }}>
            <button type="button" className="btn btn-amber" disabled={busy} onClick={() => onStartAi('PracticeAiEasy')}>
              AI Dễ
            </button>
            <button type="button" className="btn btn-danger" disabled={busy} onClick={() => onStartAi('PracticeAiHard')}>
              AI Khó
            </button>
          </div>
        </div>

        <div className="lab-panel" style={{ padding: 20 }}>
          <h2 style={{ marginTop: 0, color: '#22c55e' }}>Bộ Bài Chuẩn &amp; Thư Viện</h2>
          <p style={{ color: '#93b4d8', fontSize: '0.9rem', minHeight: 44 }}>
            Tra cứu 40 lá Main Deck, 20 lá Extra Deck, 13 thẻ dự phòng và kiến thức Hóa học THCS.
          </p>
          <button type="button" className="btn btn-ghost" style={{ width: '100%' }} onClick={() => onNavigate('decks')}>
            Mở Bộ bài chuẩn V2.2
          </button>
        </div>
      </div>

      <div className="lab-panel" style={{ padding: 16, marginTop: 18, display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10 }}>
        <span style={{ fontSize: '0.88rem', color: '#fde68a' }}>
          ⚠ Mô phỏng học tập — Tuyệt đối không tự thực hiện thí nghiệm với Na, khí Cl₂, axit ngoài đời thực.
        </span>
        <button type="button" className="btn btn-ghost" onClick={() => onNavigate('history')}>
          Xem Lịch sử trận &amp; Bảng xếp hạng
        </button>
      </div>
    </div>
  );
}

export function ProfilePage({
  profile,
  onProfileUpdated,
  onLoadSnapshot,
}: {
  profile: PlayerProfile;
  onProfileUpdated: (p: PlayerProfile) => void;
  onLoadSnapshot: (saveKey: string) => Promise<void>;
}) {
  const [displayName, setDisplayName] = useState(profile.displayName);
  const [avatarKey, setAvatarKey] = useState(profile.avatarKey);
  const [saveKey, setSaveKey] = useState('');
  const [msg, setMsg] = useState<string | null>(null);
  const [err, setErr] = useState<string | null>(null);

  const handleSaveProfile = async (e: FormEvent) => {
    e.preventDefault();
    setErr(null);
    setMsg(null);
    try {
      const updated = await api.updateProfile(displayName, avatarKey);
      onProfileUpdated(updated);
      setMsg('Đã cập nhật hồ sơ thành công.');
    } catch (ex) {
      setErr(ex instanceof Error ? ex.message : 'Lỗi cập nhật.');
    }
  };

  return (
    <div style={{ maxWidth: 820, margin: '0 auto', padding: '24px 20px', display: 'grid', gap: 18 }}>
      <div className="lab-panel" style={{ padding: 22 }}>
        <h1 style={{ marginTop: 0 }}>Hồ sơ &amp; Thống kê người chơi</h1>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(150px, 1fr))', gap: 12, marginBottom: 18 }}>
          <div className="lab-panel" style={{ padding: 12 }}>
            <div style={{ fontSize: '0.78rem', color: '#93b4d8' }}>Cấp bậc (chỉ ghép trận)</div>
            <div style={{ fontSize: '1.15rem', fontWeight: 900, color: '#facc15' }}>{profile.rankTier}</div>
          </div>
          <div className="lab-panel" style={{ padding: 12 }}>
            <div style={{ fontSize: '0.78rem', color: '#93b4d8' }}>Điểm Rank</div>
            <div style={{ fontSize: '1.15rem', fontWeight: 900 }}>{profile.rating}</div>
          </div>
          <div className="lab-panel" style={{ padding: 12 }}>
            <div style={{ fontSize: '0.78rem', color: '#93b4d8' }}>Tổng trận / Thắng</div>
            <div style={{ fontSize: '1.15rem', fontWeight: 900, color: '#22c55e' }}>
              {profile.totalMatches} / {profile.wins}
            </div>
          </div>
        </div>

        {msg && <div className="lab-panel" style={{ padding: 10, marginBottom: 12, borderColor: '#22c55e', color: '#bbf7d0' }}>{msg}</div>}
        {err && <div className="error-banner">{err}</div>}

        <form onSubmit={handleSaveProfile}>
          <div className="form-field">
            <label htmlFor="prof-name">Tên hiển thị</label>
            <input id="prof-name" value={displayName} onChange={(e) => setDisplayName(e.target.value)} required minLength={2} />
          </div>
          <div className="form-field">
            <label htmlFor="prof-avatar">Ảnh đại diện</label>
            <select id="prof-avatar" value={avatarKey} onChange={(e) => setAvatarKey(e.target.value)}>
              <option value="avatar-player">Nhà giả kim Xanh</option>
              <option value="avatar-opp">Nhà nghiên cứu Đỏ</option>
            </select>
          </div>
          <button type="submit" className="btn btn-primary">Lưu thông tin hồ sơ</button>
        </form>
      </div>

      <div className="lab-panel" style={{ padding: 22 }}>
        <h2 style={{ marginTop: 0 }}>Khôi phục ván đấu đã lưu (JSON Save/Load)</h2>
        <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
          <input
            aria-label="Mã khóa ván đã lưu"
            placeholder="Nhập mã save (vd: match_...)"
            value={saveKey}
            onChange={(e) => setSaveKey(e.target.value)}
            style={{ flex: 1, minWidth: 220, padding: '10px 12px', borderRadius: 8, background: '#061226', color: '#fff', border: '1px solid #48c8fa' }}
          />
          <button
            type="button"
            className="btn btn-purple"
            onClick={() => void onLoadSnapshot(saveKey.trim())}
            disabled={!saveKey.trim()}
          >
            Tải ván đấu
          </button>
        </div>
      </div>
    </div>
  );
}

export function QuickMatchPage({
  onCancelBack,
  onMatchFound,
}: {
  onCancelBack: () => void;
  onMatchFound: (room: RoomDto, match?: MatchView) => void;
}) {
  const [searching, setSearching] = useState(false);
  const [elapsed, setElapsed] = useState(0);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!searching) return;
    const tId = window.setInterval(() => setElapsed((s) => s + 1), 1000);
    const pollId = window.setInterval(async () => {
      try {
        const active = await api.getActiveMatch();
        if (active) {
          setSearching(false);
          const room = await api.getCurrentRoom();
          onMatchFound(
            room ?? {
              roomId: active.roomId ?? active.matchId,
              roomCode: active.roomCode ?? 'QM',
              hostPlayerId: active.self.playerId,
              status: 'Playing',
              mode: 'QuickMatch',
              createdAtUtc: active.serverUtcNow,
              expiresAtUtc: active.serverUtcNow,
              matchId: active.matchId,
              participants: [],
            },
            active,
          );
        }
      } catch {
        // polling continues
      }
    }, 1500);
    return () => {
      window.clearInterval(tId);
      window.clearInterval(pollId);
    };
  }, [searching, onMatchFound]);

  const startSearch = async () => {
    setError(null);
    try {
      await api.enqueueQuickMatch();
      setElapsed(0);
      setSearching(true);
    } catch (ex) {
      setError(ex instanceof Error ? ex.message : 'Không thể vào hàng đợi.');
    }
  };

  const cancelSearch = async () => {
    try {
      await api.cancelQuickMatch();
    } finally {
      setSearching(false);
      onCancelBack();
    }
  };

  return (
    <div style={{ maxWidth: 620, margin: '40px auto', padding: '0 20px' }}>
      <div className="lab-panel" style={{ padding: 28, textAlign: 'center' }}>
        <h1 style={{ marginTop: 0, color: '#48c8fa' }}>Đấu Nhanh 1v1 Online</h1>
        <p style={{ color: '#93b4d8' }}>
          Hệ thống ghép đối thủ theo Rank và mở rộng ngưỡng dần theo thời gian chờ. Cả hai dùng Bộ bài chuẩn V2.2.
        </p>
        {error && <div className="error-banner">{error}</div>}
        {searching ? (
          <div style={{ marginTop: 20 }}>
            <div style={{ fontSize: '1.25rem', fontWeight: 900, color: '#facc15', marginBottom: 8 }}>
              Đang tìm đối thủ... ({elapsed}s)
            </div>
            <button type="button" className="btn btn-danger" onClick={() => void cancelSearch()}>
              Hủy tìm trận
            </button>
          </div>
        ) : (
          <div style={{ display: 'flex', justifyContent: 'center', gap: 12, marginTop: 18 }}>
            <button type="button" className="btn btn-primary" onClick={() => void startSearch()}>
              Bắt đầu ghép trận
            </button>
            <button type="button" className="btn btn-ghost" onClick={onCancelBack}>
              Quay lại
            </button>
          </div>
        )}
      </div>
    </div>
  );
}

export function PrivateRoomPage({
  currentRoom,
  selfPlayerId,
  onRoomUpdated,
  onMatchStarted,
  onBackMenu,
}: {
  currentRoom: RoomDto | null;
  selfPlayerId: string;
  onRoomUpdated: (room: RoomDto | null) => void;
  onMatchStarted: (matchId: string) => void;
  onBackMenu: () => void;
}) {
  const [joinCode, setJoinCode] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!currentRoom) return;
    if (currentRoom.status === 'Playing' && currentRoom.matchId) {
      onMatchStarted(currentRoom.matchId);
      return;
    }
    const id = window.setInterval(async () => {
      try {
        const fresh = await api.getCurrentRoom();
        if (fresh) {
          onRoomUpdated(fresh);
          if (fresh.status === 'Playing' && fresh.matchId) {
            onMatchStarted(fresh.matchId);
          }
        }
      } catch {
        // ignore transient poll error
      }
    }, 1500);
    return () => window.clearInterval(id);
  }, [currentRoom, onRoomUpdated, onMatchStarted]);

  const handleCreate = async () => {
    setError(null);
    setBusy(true);
    try {
      const room = await api.createRoom();
      onRoomUpdated(room);
    } catch (ex) {
      setError(ex instanceof Error ? ex.message : 'Không thể tạo phòng.');
    } finally {
      setBusy(false);
    }
  };

  const handleJoin = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      const room = await api.joinRoom(joinCode.trim().toUpperCase());
      onRoomUpdated(room);
    } catch (ex) {
      setError(ex instanceof Error ? ex.message : 'Không thể vào phòng.');
    } finally {
      setBusy(false);
    }
  };

  if (currentRoom) {
    const me = currentRoom.participants.find((p) => p.playerId === selfPlayerId);
    return (
      <div style={{ maxWidth: 740, margin: '30px auto', padding: '0 20px' }}>
        <div className="lab-panel" style={{ padding: 26 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: 12, alignItems: 'center' }}>
            <div>
              <div style={{ fontSize: '0.82rem', color: '#93b4d8' }}>PHÒNG ĐẤU RIÊNG · {currentRoom.status}</div>
              <h1 style={{ margin: '4px 0', fontSize: '2rem', letterSpacing: '0.16em', color: '#48c8fa' }}>
                {currentRoom.roomCode}
              </h1>
            </div>
            <button
              type="button"
              className="btn btn-ghost"
              onClick={() => void navigator.clipboard?.writeText(currentRoom.roomCode)}
            >
              Sao chép mã phòng
            </button>
          </div>

          {error && <div className="error-banner">{error}</div>}

          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 14, marginTop: 18 }}>
            {[0, 1].map((idx) => {
              const p = currentRoom.participants[idx];
              return (
                <div key={idx} className="lab-panel" style={{ padding: 16 }}>
                  {p ? (
                    <>
                      <div style={{ fontWeight: 900, fontSize: '1.05rem' }}>{p.displayName}</div>
                      <div style={{ fontSize: '0.84rem', color: '#93b4d8', marginTop: 4 }}>
                        {p.rankTier} ({p.rating}) {p.playerId === currentRoom.hostPlayerId ? '· Chủ phòng' : ''}
                      </div>
                      <div style={{ marginTop: 10, fontWeight: 800, color: p.isReady ? '#22c55e' : '#facc15' }}>
                        {p.isReady ? '✓ ĐÃ SẴN SÀNG' : '⏳ CHƯA SẴN SÀNG'}
                      </div>
                    </>
                  ) : (
                    <div style={{ color: '#93b4d8', padding: '18px 0', textAlign: 'center' }}>
                      Đang chờ người chơi thứ 2 nhập mã...
                    </div>
                  )}
                </div>
              );
            })}
          </div>

          <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: 20, gap: 10 }}>
            <button
              type="button"
              className="btn btn-danger"
              onClick={async () => {
                await api.leaveRoom(currentRoom.roomId);
                onRoomUpdated(null);
                onBackMenu();
              }}
            >
              Rời phòng
            </button>
            <button
              type="button"
              className={`btn ${me?.isReady ? 'btn-amber' : 'btn-primary'}`}
              disabled={currentRoom.participants.length < 2}
              onClick={async () => {
                const updated = await api.setReady(currentRoom.roomId, !me?.isReady);
                onRoomUpdated(updated);
                if (updated.status === 'Playing' && updated.matchId) {
                  onMatchStarted(updated.matchId);
                }
              }}
            >
              {me?.isReady ? 'Hủy Sẵn sàng' : 'Sẵn sàng vào trận'}
            </button>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div style={{ maxWidth: 780, margin: '30px auto', padding: '0 20px' }}>
      {error && <div className="error-banner">{error}</div>}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(280px, 1fr))', gap: 18 }}>
        <div className="lab-panel" style={{ padding: 24 }}>
          <h2 style={{ marginTop: 0, color: '#c084fc' }}>Tạo phòng riêng</h2>
          <p style={{ color: '#93b4d8', fontSize: '0.9rem' }}>
            Hệ thống sinh mã phòng 6 ký tự (loại bỏ O/0, I/1) để bạn gửi cho đối thủ.
          </p>
          <button type="button" className="btn btn-purple" style={{ width: '100%' }} disabled={busy} onClick={() => void handleCreate()}>
            Tạo phòng mới
          </button>
        </div>

        <div className="lab-panel" style={{ padding: 24 }}>
          <h2 style={{ marginTop: 0, color: '#48c8fa' }}>Tham gia bằng mã</h2>
          <form onSubmit={handleJoin}>
            <div className="form-field">
              <label htmlFor="room-code-input">Mã phòng 6 ký tự</label>
              <input
                id="room-code-input"
                name="roomCode"
                type="text"
                autoCorrect="off"
                autoCapitalize="characters"
                spellCheck={false}
                maxLength={6}
                required
                value={joinCode}
                onChange={(e) => setJoinCode(e.target.value.toUpperCase())}
                placeholder="VD: A7K9P2"
              />
            </div>
            <button type="submit" className="btn btn-primary" style={{ width: '100%' }} disabled={busy}>
              Vào phòng
            </button>
          </form>
        </div>
      </div>
    </div>
  );
}

export function HistoryLeaderboardPage() {
  const [history, setHistory] = useState<MatchHistorySummary[]>([]);
  const [leaderboard, setLeaderboard] = useState<LeaderboardEntry[]>([]);
  const [selectedDetail, setSelectedDetail] = useState<MatchHistoryDetail | null>(null);

  useEffect(() => {
    void api.getHistory().then(setHistory).catch(() => {});
    void api.getLeaderboard().then(setLeaderboard).catch(() => {});
  }, []);

  return (
    <div style={{ maxWidth: 1180, margin: '0 auto', padding: '22px 20px', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(340px, 1fr))', gap: 18 }}>
      <div className="lab-panel" style={{ padding: 20 }}>
        <h2 style={{ marginTop: 0, color: '#48c8fa' }}>Lịch sử trận đấu gần đây</h2>
        {history.length === 0 ? (
          <div style={{ color: '#93b4d8' }}>Chưa có trận đấu nào hoàn thành.</div>
        ) : (
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            {history.map((h) => (
              <div key={h.matchId} className="lab-panel" style={{ padding: 12 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 800 }}>
                  <span>
                    {h.playerAName} ({h.finalLpA}) vs {h.playerBName} ({h.finalLpB})
                  </span>
                  <span style={{ color: '#facc15' }}>{h.winnerName}</span>
                </div>
                <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: 6, fontSize: '0.8rem', color: '#93b4d8' }}>
                  <span>{h.mode} · {h.totalTurns} lượt · {h.endReason}</span>
                  <button
                    type="button"
                    className="btn btn-ghost"
                    style={{ padding: '3px 9px', fontSize: '0.78rem' }}
                    onClick={async () => setSelectedDetail(await api.getHistoryDetail(h.matchId))}
                  >
                    Xem nhật ký
                  </button>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      <div className="lab-panel" style={{ padding: 20 }}>
        <h2 style={{ marginTop: 0, color: '#facc15' }}>Bảng xếp hạng (Chỉ hiển thị thành tích)</h2>
        {leaderboard.length === 0 ? (
          <div style={{ color: '#93b4d8' }}>Chưa có dữ liệu xếp hạng.</div>
        ) : (
          <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: '0.9rem' }}>
            <thead>
              <tr style={{ textAlign: 'left', color: '#93b4d8', borderBottom: '1px solid rgba(72,200,250,0.3)' }}>
                <th style={{ padding: 8 }}>#</th>
                <th style={{ padding: 8 }}>Người chơi</th>
                <th style={{ padding: 8 }}>Cấp</th>
                <th style={{ padding: 8 }}>Điểm</th>
                <th style={{ padding: 8 }}>Thắng</th>
              </tr>
            </thead>
            <tbody>
              {leaderboard.map((row) => (
                <tr key={row.playerId} style={{ borderBottom: '1px solid rgba(255,255,255,0.06)' }}>
                  <td style={{ padding: 8, fontWeight: 800 }}>{row.rankPosition}</td>
                  <td style={{ padding: 8 }}>{row.displayName}</td>
                  <td style={{ padding: 8, color: '#48c8fa' }}>{row.rankTier}</td>
                  <td style={{ padding: 8, fontWeight: 800, color: '#facc15' }}>{row.rating}</td>
                  <td style={{ padding: 8 }}>{row.wins}/{row.totalMatches}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      {selectedDetail && (
        <div className="lab-panel" style={{ padding: 20, gridColumn: '1 / -1' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <h3 style={{ margin: 0, color: '#48c8fa' }}>Nhật ký diễn biến trận</h3>
            <button type="button" className="btn btn-ghost" onClick={() => setSelectedDetail(null)}>Đóng</button>
          </div>
          <div style={{ maxHeight: 260, overflowY: 'auto', marginTop: 10, fontSize: '0.86rem' }}>
            {selectedDetail.actionLogs.map((log) => (
              <div key={log.sequence} style={{ padding: '5px 0', borderBottom: '1px solid rgba(255,255,255,0.06)' }}>
                <strong>[Lượt {log.turnNumber}]</strong> {log.actionSummary}
                {log.lpAfterA !== null && log.lpAfterB !== null ? ` (LP: ${log.lpAfterA} – ${log.lpAfterB})` : ''}
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}

export function SettingsGuidePage({ onProfileUpdated }: { onProfileUpdated: (p: PlayerProfile) => void }) {
  const [audio, setAudio] = useState<AudioSettings>(audioManager.getSettings());
  const [savedNotice, setSavedNotice] = useState(false);

  const applyAndPersist = async (next: AudioSettings) => {
    setAudio(next);
    audioManager.updateSettings(next);
    try {
      const updated = await api.updateAudio(next);
      onProfileUpdated(updated);
      setSavedNotice(true);
      window.setTimeout(() => setSavedNotice(false), 1800);
    } catch {
      // localStorage already updated
    }
  };

  return (
    <div style={{ maxWidth: 920, margin: '0 auto', padding: '22px 20px', display: 'grid', gap: 18 }}>
      <div className="lab-panel" style={{ padding: 22 }}>
        <h1 style={{ marginTop: 0, color: '#48c8fa' }}>Cài đặt Âm thanh (BGM &amp; SFX)</h1>
        {savedNotice && <div style={{ color: '#22c55e', fontWeight: 700, marginBottom: 8 }}>✓ Đã lưu cấu hình âm thanh bền vững</div>}
        <div style={{ display: 'grid', gap: 14 }}>
          <label style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <input
              type="checkbox"
              checked={audio.bgmEnabled}
              onChange={(e) => void applyAndPersist({ ...audio, bgmEnabled: e.target.checked })}
            />
            <span>Bật nhạc nền phòng thí nghiệm (BGM)</span>
          </label>
          <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
            <span style={{ width: 130 }}>Âm lượng BGM:</span>
            <input
              type="range"
              min={0}
              max={1}
              step={0.05}
              value={audio.bgmVolume}
              onChange={(e) => void applyAndPersist({ ...audio, bgmVolume: Number(e.target.value) })}
            />
            <span>{Math.round(audio.bgmVolume * 100)}%</span>
          </div>

          <label style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <input
              type="checkbox"
              checked={audio.sfxEnabled}
              onChange={(e) => void applyAndPersist({ ...audio, sfxEnabled: e.target.checked })}
            />
            <span>Bật hiệu ứng âm thanh thao tác (SFX)</span>
          </label>
          <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
            <span style={{ width: 130 }}>Âm lượng SFX:</span>
            <input
              type="range"
              min={0}
              max={1}
              step={0.05}
              value={audio.sfxVolume}
              onChange={(e) => void applyAndPersist({ ...audio, sfxVolume: Number(e.target.value) })}
            />
            <span>{Math.round(audio.sfxVolume * 100)}%</span>
          </div>
          <div>
            <button type="button" className="btn btn-ghost" onClick={() => audioManager.playSfx('synthesize')}>
              Thử âm thanh Tổng hợp
            </button>
          </div>
        </div>
      </div>

      <div className="lab-panel" style={{ padding: 22, lineHeight: 1.55, fontSize: '0.92rem' }}>
        <h2 style={{ marginTop: 0, color: '#facc15' }}>Tóm tắt Luật chơi V2.2 (Bộ bài chuẩn 1v1)</h2>
        <ul>
          <li><strong>Bộ bài chuẩn:</strong> 40 Main Deck (24 Nguyên tố, 5 Phép, 4 Bẫy, 3 Cân Bằng, 4 Thử Thách) + 20 Extra Deck.</li>
          <li><strong>Sân đấu:</strong> Tối đa <strong>5 vị trí Nguyên tố/Hợp chất</strong> và <strong>2 vị trí Phép/Bẫy</strong> mỗi bên; lá Thử Thách không chiếm ô sân.</li>
          <li><strong>LP &amp; Thời gian:</strong> Bắt đầu 4.000 LP (tối đa 5.000 LP); mỗi lượt 60 giây; mỗi trận tối đa 30 phút; câu hỏi Thử Thách 20 giây (+300 LP).</li>
          <li><strong>Tổng hợp Hợp chất:</strong> Đơn giản (≤2 nguyên tố, chỉ số ≤2) không cần Cân Bằng; Phức tạp (≥3 nguyên tố hoặc có chỉ số ≥3) bắt buộc thêm 1 lá Cân Bằng nguyên tử.</li>
        </ul>
      </div>
    </div>
  );
}

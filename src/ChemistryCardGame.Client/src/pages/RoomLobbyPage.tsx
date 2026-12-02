import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, ApiError } from '../services/apiClient';
import { signalRClient } from '../services/signalRClient';
import type { PlayerProfileDto, RoomSnapshotDto } from '../types/api';

export function RoomLobbyPage({ profile }: { profile: PlayerProfileDto }) {
  const { code = '' } = useParams();
  const navigate = useNavigate();
  const [room, setRoom] = useState<RoomSnapshotDto | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!code) return;
    let active = true;

    const load = async () => {
      try {
        const snap = await api.getRoom(code);
        if (!active) return;
        setRoom(snap);
        if (snap.matchId) navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${snap.matchId}`);
      } catch (ex) {
        if (active) setError(ex instanceof ApiError ? ex.message : 'Không tải được thông tin phòng.');
      }
    };

    void load();
    void signalRClient.joinRoomChannel(code);
    const offUpdate = signalRClient.onRoomUpdated((updated) => {
      if (updated.roomCode.toUpperCase() === code.toUpperCase()) {
        setRoom(updated);
        if (updated.matchId) navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${updated.matchId}`);
      }
    });

    const poll = window.setInterval(() => void load(), 2500);

    return () => {
      active = false;
      offUpdate();
      window.clearInterval(poll);
      void signalRClient.leaveRoomChannel(code);
    };
  }, [code, navigate]);

  const myParticipant = room?.players.find((p) => p.playerId === profile.playerId);

  const handleToggleReady = async () => {
    if (!room || !myParticipant) return;
    setBusy(true);
    setError(null);
    try {
      const updated = await api.setRoomReady(room.roomCode, !myParticipant.isReady);
      setRoom(updated);
      if (updated.matchId) navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${updated.matchId}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể cập nhật trạng thái Sẵn sàng.');
    } finally {
      setBusy(false);
    }
  };

  const handleLeave = async () => {
    if (room) await api.leaveRoom(room.roomCode);
    navigate('/dau-tri-the-bai-hoa-hoc/phong-rieng');
  };

  return (
    <div className="page-shell">
      <div className="lab-panel" style={{ maxWidth: 860, margin: '0 auto' }}>
        <div className="lab-panel-header">
          <div>
            <h2 className="section-title">PHÒNG ĐẤU 1V1 · BỘ BÀI CHUẨN V2.2</h2>
            <p className="muted-text">
              Trạng thái phòng: <strong>{room?.status || '...'}</strong> · Bộ bài khóa chuẩn: 40 Main + 20 Extra
            </p>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <div
              style={{
                fontFamily: 'var(--font-mono)',
                fontSize: 22,
                fontWeight: 800,
                letterSpacing: '0.16em',
                padding: '6px 14px',
                borderRadius: 8,
                background: 'var(--bg-card-formula)',
                border: '1.5px solid var(--cat-compound)',
                color: 'var(--cat-compound)',
              }}
            >
              {code.toUpperCase()}
            </div>
            <button
              className="btn btn-ghost btn-sm"
              onClick={() => {
                void navigator.clipboard?.writeText(code.toUpperCase());
                setCopied(true);
                window.setTimeout(() => setCopied(false), 1800);
              }}
            >
              {copied ? '✓ Đã chép' : '📋 Sao chép mã'}
            </button>
          </div>
        </div>

        {error && <div className="error-banner">{error}</div>}

        <div className="two-col-grid" style={{ marginBottom: 20 }}>
          {[0, 1].map((slot) => {
            const p = room?.players[slot];
            return (
              <div
                key={slot}
                className="lab-panel"
                style={{
                  borderColor: p?.isReady ? 'var(--cat-spell)' : 'rgba(72, 200, 250, 0.35)',
                  minHeight: 150,
                  display: 'flex',
                  flexDirection: 'column',
                  justifyContent: 'space-between',
                }}
              >
                {p ? (
                  <>
                    <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
                      <img
                        src={`/assets/arena/${p.avatarKey || 'avatar-player'}.png`}
                        alt={p.displayName}
                        width={56}
                        height={56}
                        style={{ borderRadius: 10, border: '2px solid var(--cat-element)' }}
                      />
                      <div>
                        <div style={{ fontWeight: 800, fontSize: 16 }}>
                          {p.displayName} {p.isHost && <span className="brand-badge">Chủ phòng</span>}
                        </div>
                        <div className="rank-chip" style={{ marginTop: 4 }}>
                          ★ {p.rankTier} ({p.rating} MMR)
                        </div>
                      </div>
                    </div>
                    <div
                      style={{
                        marginTop: 14,
                        fontWeight: 800,
                        fontSize: 13,
                        color: p.isReady ? 'var(--cat-spell)' : 'var(--hud-turn-gold)',
                      }}
                    >
                      {p.isReady ? '✓ ĐÃ SẴN SÀNG' : '⏳ CHƯA SẴN SÀNG'}
                    </div>
                  </>
                ) : (
                  <div style={{ margin: 'auto', textAlign: 'center', color: 'var(--card-meta-muted)' }}>
                    ⏳ Đang chờ người chơi thứ 2 nhập mã <strong>{code.toUpperCase()}</strong>...
                  </div>
                )}
              </div>
            );
          })}
        </div>

        <div style={{ display: 'flex', justifyContent: 'space-between', gap: 12 }}>
          <button className="btn btn-ghost" onClick={() => void handleLeave()}>
            ← Rời phòng
          </button>
          <button
            className={`btn ${myParticipant?.isReady ? 'btn-gold' : 'btn-success'}`}
            disabled={busy || !room || room.players.length < 2}
            onClick={() => void handleToggleReady()}
          >
            {myParticipant?.isReady ? 'Hủy Sẵn sàng' : '✓ XÁC NHẬN SẴN SÀNG (BẮT ĐẦU KHI CẢ 2 READY)'}
          </button>
        </div>
      </div>
    </div>
  );
}

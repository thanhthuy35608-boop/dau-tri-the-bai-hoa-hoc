import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, ApiError } from '../services/apiClient';
import { signalRClient } from '../services/signalRClient';
import type { MatchmakingStatusDto, PlayerProfileDto } from '../types/api';

export function MatchmakingPage({ profile: _profile }: { profile: PlayerProfileDto }) {
  const navigate = useNavigate();
  const [status, setStatus] = useState<MatchmakingStatusDto | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    void api.getQueueStatus().then((s) => {
      setStatus(s);
      if (s.matchedMatchId) navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${s.matchedMatchId}`);
    });

    const offFound = signalRClient.onMatchFound(({ matchId }) => {
      navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${matchId}`);
    });

    const poll = window.setInterval(() => {
      void api.getQueueStatus().then((s) => {
        setStatus(s);
        if (s.matchedMatchId) navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${s.matchedMatchId}`);
      });
    }, 2000);

    return () => {
      offFound();
      window.clearInterval(poll);
    };
  }, [navigate]);

  const handleJoin = async () => {
    setError(null);
    setBusy(true);
    try {
      const s = await api.joinQueue();
      setStatus(s);
      if (s.matchedMatchId) navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${s.matchedMatchId}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể vào hàng đợi ghép trận.');
    } finally {
      setBusy(false);
    }
  };

  const handleCancel = async () => {
    setError(null);
    setBusy(true);
    try {
      const s = await api.cancelQueue();
      setStatus(s);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể hủy ghép trận.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="page-shell">
      <div className="lab-panel" style={{ maxWidth: 680, margin: '0 auto', textAlign: 'center' }}>
        <h2 className="section-title" style={{ marginBottom: 22 }}>
          ⚡ ĐẤU NHANH 1V1 ONLINE (MATCHMAKING QUEUE)
        </h2>

        {error && <div className="error-banner">{error}</div>}

        {status?.inQueue ? (
          <div className="lab-panel" style={{ borderColor: 'var(--cat-element)', marginBottom: 18 }}>
            <div style={{ fontSize: 18, fontWeight: 800, color: 'var(--cat-element)' }}>
              🔍 Đang tìm đối thủ xứng tầm...
            </div>
            <div style={{ fontFamily: 'var(--font-mono)', fontSize: 28, fontWeight: 800, margin: '10px 0' }}>
              {status.waitSeconds}s
            </div>
            <p className="muted-text">
              Biên độ ghép hiện tại: <strong>±{status.currentSearchRange} MMR</strong>
            </p>
            <button className="btn btn-danger" style={{ marginTop: 14 }} disabled={busy} onClick={() => void handleCancel()}>
              ✕ Hủy tìm trận
            </button>
          </div>
        ) : (
          <button className="btn btn-primary" style={{ padding: '14px 28px', fontSize: 15 }} disabled={busy} onClick={() => void handleJoin()}>
            ⚡ Bắt đầu tìm trận 1v1
          </button>
        )}
      </div>
    </div>
  );
}

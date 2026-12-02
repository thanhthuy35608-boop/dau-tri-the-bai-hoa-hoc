import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, ApiError } from '../services/apiClient';
import { audioService } from '../services/audioService';
import type { SavedMatchSummaryDto } from '../types/api';

export function PracticePage() {
  const navigate = useNavigate();
  const [saves, setSaves] = useState<SavedMatchSummaryDto[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const loadSaves = async () => {
    try {
      setSaves(await api.listSaves());
    } catch {
      // ignore initial
    }
  };

  useEffect(() => {
    void loadSaves();
  }, []);

  const handleStartAi = async (difficulty: 'Easy' | 'Hard') => {
    setError(null);
    setBusy(true);
    audioService.startBgmOnInteraction();
    audioService.playSfx('click');
    try {
      const match = await api.startPracticeAi(difficulty);
      navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${match.matchId}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể khởi tạo trận AI.');
    } finally {
      setBusy(false);
    }
  };

  const handleLoadSave = async (saveId: string) => {
    setError(null);
    setBusy(true);
    try {
      const match = await api.loadSave(saveId);
      navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${match.matchId}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Tệp lưu JSON bị hỏng hoặc không tương thích.');
    } finally {
      setBusy(false);
    }
  };

  const handleDeleteSave = async (saveId: string) => {
    await api.deleteSave(saveId);
    await loadSaves();
  };

  return (
    <div className="page-shell">
      {error && <div className="error-banner">{error}</div>}
      <div className="two-col-grid">
        <div className="lab-panel">
          <h2 className="section-title" style={{ color: 'var(--cat-spell)' }}>
            🤖 LUYỆN TẬP ĐẤU AI (ĐỦ 93 LOẠI THẺ · 41 MAIN + 66 EXTRA)
          </h2>
          <p className="muted-text" style={{ margin: '8px 0 18px', lineHeight: 1.55 }}>
            Hai chiến lược AI (GoF Strategy) chạy hoàn toàn trên dữ liệu công khai. Khi tới lượt, AI sẽ đặt bài trước{' '}
            <strong>5 giây</strong> để bạn quan sát rồi mới tấn công.
          </p>

          <div className="mode-cards">
            <button
              className="mode-card"
              style={{ padding: '16px 20px' }}
              disabled={busy}
              onClick={() => void handleStartAi('Easy')}
            >
              <div style={{ fontWeight: 800, fontSize: 16, color: 'var(--cat-spell)' }}>
                🌱 AI Cơ bản
              </div>
              <span className="btn btn-success btn-sm">Chơi ngay</span>
            </button>

            <button
              className="mode-card"
              style={{ padding: '16px 20px', borderColor: 'rgba(255, 225, 138, 0.5)' }}
              disabled={busy}
              onClick={() => void handleStartAi('Hard')}
            >
              <div style={{ fontWeight: 800, fontSize: 16, color: 'var(--tier-gold)' }}>
                🧠 Thử thách AI
              </div>
              <span className="btn btn-gold btn-sm">Thách đấu</span>
            </button>
          </div>
        </div>

        <div className="lab-panel">
          <div className="lab-panel-header">
            <h2 className="section-title">💾 BẢN LƯU TRẬN ĐẤU</h2>
          </div>

          {saves.length === 0 ? (
            <p className="muted-text">Chưa có bản lưu nào. Bạn có thể bấm nút 💾 Lưu trong trận đấu.</p>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              {saves.map((s) => (
                <div
                  key={s.saveId}
                  className="lab-panel"
                  style={{ padding: 12, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}
                >
                  <div>
                    <div style={{ fontWeight: 800, fontSize: 14 }}>{s.saveName}</div>
                    <div className="muted-text" style={{ fontSize: 12 }}>
                      Lượt {s.turnNumber} · LP: {s.viewerLp} vs {s.opponentLp} · Schema v{s.schemaVersion}
                    </div>
                  </div>
                  <div style={{ display: 'flex', gap: 6 }}>
                    <button className="btn btn-primary btn-sm" disabled={busy} onClick={() => void handleLoadSave(s.saveId)}>
                      ▶ Tải tiếp
                    </button>
                    <button className="btn btn-danger btn-sm" disabled={busy} onClick={() => void handleDeleteSave(s.saveId)}>
                      ✕
                    </button>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

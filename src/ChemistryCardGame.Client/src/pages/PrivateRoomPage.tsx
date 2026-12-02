import { useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, ApiError } from '../services/apiClient';
import { audioService } from '../services/audioService';

export function PrivateRoomPage() {
  const navigate = useNavigate();
  const [joinCode, setJoinCode] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const handleCreate = async () => {
    setError(null);
    setBusy(true);
    audioService.playSfx('click');
    try {
      const room = await api.createRoom();
      navigate(`/dau-tri-the-bai-hoa-hoc/phong-rieng/${room.roomCode}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể tạo phòng riêng.');
    } finally {
      setBusy(false);
    }
  };

  const handleJoin = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setBusy(true);
    audioService.playSfx('click');
    try {
      const room = await api.joinRoom(joinCode.trim().toUpperCase());
      navigate(`/dau-tri-the-bai-hoa-hoc/phong-rieng/${room.roomCode}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể vào phòng.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="page-shell">
      {error && <div className="error-banner">{error}</div>}
      <div className="two-col-grid">
        <div className="lab-panel">
          <h2 className="section-title" style={{ color: 'var(--cat-compound)', marginBottom: 18 }}>
            🔑 TẠO PHÒNG RIÊNG MỚI
          </h2>
          <button className="btn btn-purple" disabled={busy} onClick={() => void handleCreate()}>
            {busy ? 'Đang tạo...' : '+ Tạo phòng riêng 1v1'}
          </button>
        </div>

        <div className="lab-panel">
          <h2 className="section-title" style={{ color: 'var(--cat-element)', marginBottom: 18 }}>
            🚪 VÀO PHÒNG BẰNG MÃ
          </h2>
          <form onSubmit={(e) => void handleJoin(e)} style={{ display: 'flex', gap: 10 }}>
            <input
              className="form-input"
              style={{ flex: 1, fontFamily: 'var(--font-mono)', fontSize: 18, textTransform: 'uppercase', letterSpacing: '0.15em' }}
              placeholder="VD: K7M4P9"
              value={joinCode}
              onChange={(e) => setJoinCode(e.target.value.toUpperCase())}
              maxLength={10}
              required
            />
            <button type="submit" className="btn btn-primary" disabled={busy || joinCode.trim().length < 4}>
              Vào phòng →
            </button>
          </form>
        </div>
      </div>
    </div>
  );
}

import { useState, type FormEvent } from 'react';
import { api, ApiError, saveAuthSession } from '../services/apiClient';
import { audioService } from '../services/audioService';
import type { PlayerProfileDto } from '../types/api';

export function AuthPage({ onAuthenticated }: { onAuthenticated: (profile: PlayerProfileDto) => void }) {
  const [mode, setMode] = useState<'login' | 'register'>('login');
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [avatarKey, setAvatarKey] = useState('avatar-player');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setBusy(true);
    audioService.startBgmOnInteraction();
    audioService.playSfx('click');

    try {
      const res =
        mode === 'register'
          ? await api.register(username, password, displayName || username, avatarKey)
          : await api.login(username, password);
      saveAuthSession(res);
      audioService.applySettings(res.profile.audioSettings);
      onAuthenticated(res.profile);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Không thể kết nối máy chủ.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div
      style={{
        minHeight: '100vh',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        padding: 20,
        backgroundImage: "linear-gradient(180deg, rgba(4,20,46,0.82), rgba(4,20,46,0.92)), url('/assets/arena/lab-bg.png')",
        backgroundSize: 'cover',
        backgroundPosition: 'center',
      }}
    >
      <div className="lab-panel" style={{ maxWidth: 460, width: '100%' }}>
        <div style={{ textAlign: 'center', marginBottom: 20 }}>
          <img src="/assets/arena/emblem-atom-deck.svg" alt="" width={54} height={54} />
          <h1 className="section-title" style={{ fontSize: 24, marginTop: 8 }}>
            HÓA HỌC CHIẾN THUẬT
          </h1>
          <p className="muted-text" style={{ marginTop: 4 }}>
            Phiên bản V2.2 · Bộ bài chuẩn 1v1 (40 Main + 20 Extra) cho học sinh THCS
          </p>
        </div>

        <div className="tabs-row" style={{ justifyContent: 'center' }}>
          <button
            type="button"
            className={`tab-btn ${mode === 'login' ? 'active' : ''}`}
            onClick={() => {
              setMode('login');
              setError(null);
            }}
          >
            Đăng nhập
          </button>
          <button
            type="button"
            className={`tab-btn ${mode === 'register' ? 'active' : ''}`}
            onClick={() => {
              setMode('register');
              setError(null);
            }}
          >
            Đăng ký tài khoản
          </button>
        </div>

        {error && <div className="error-banner">{error}</div>}

        <form onSubmit={(e) => void handleSubmit(e)}>
          <div className="form-group">
            <label className="form-label" htmlFor="auth-username">
              Tên đăng nhập
            </label>
            <input
              id="auth-username"
              className="form-input"
              placeholder="vd: nguyen_an_8a"
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              required
              minLength={3}
            />
          </div>

          {mode === 'register' && (
            <>
              <div className="form-group">
                <label className="form-label" htmlFor="auth-display">
                  Tên hiển thị trong trận
                </label>
                <input
                  id="auth-display"
                  className="form-input"
                  placeholder="vd: Nhà Giả Kim 8A"
                  value={displayName}
                  onChange={(e) => setDisplayName(e.target.value)}
                  required
                  minLength={2}
                />
              </div>

              <div className="form-group">
                <label className="form-label">Chọn ảnh đại diện phòng thí nghiệm</label>
                <div style={{ display: 'flex', gap: 12 }}>
                  {[
                    { key: 'avatar-player', label: 'Nhà Hóa học Xanh' },
                    { key: 'avatar-opponent', label: 'Nhà Hóa học Đỏ' },
                  ].map((av) => (
                    <button
                      key={av.key}
                      type="button"
                      className={`btn btn-sm ${avatarKey === av.key ? 'btn-primary' : 'btn-ghost'}`}
                      onClick={() => setAvatarKey(av.key)}
                      style={{ flex: 1 }}
                    >
                      <img
                        src={`/assets/arena/${av.key}.png`}
                        alt={av.label}
                        width={28}
                        height={28}
                        style={{ borderRadius: '50%' }}
                      />
                      {av.label}
                    </button>
                  ))}
                </div>
              </div>
            </>
          )}

          <div className="form-group">
            <label className="form-label" htmlFor="auth-password">
              Mật khẩu (tối thiểu 6 ký tự)
            </label>
            <input
              id="auth-password"
              type="password"
              className="form-input"
              placeholder="••••••"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              required
              minLength={6}
            />
          </div>

          <button type="submit" className="btn btn-primary" style={{ width: '100%', padding: '12px' }} disabled={busy}>
            {busy ? 'Đang xác thực...' : mode === 'register' ? 'Tạo tài khoản & Vào phòng thí nghiệm' : 'Đăng nhập'}
          </button>
        </form>

        <div className="safety-banner" style={{ marginTop: 16 }}>
          ⚠ Mô phỏng học tập THCS — Không tự thực hiện thí nghiệm hóa học ngoài lớp.
        </div>
      </div>
    </div>
  );
}

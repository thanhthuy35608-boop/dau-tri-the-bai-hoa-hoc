import { useState, type FormEvent } from 'react';
import { api, setStoredToken } from '../services/apiClient';
import { audioManager } from '../services/audioManager';
import type { PlayerProfile } from '../types/game';

interface AuthPageProps {
  onAuthenticated: (profile: PlayerProfile) => void;
}

export function AuthPage({ onAuthenticated }: AuthPageProps) {
  const [mode, setMode] = useState<'login' | 'register'>('login');
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [avatarKey, setAvatarKey] = useState('avatar-player');
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    if (username.trim().length < 3) {
      setError('Tên đăng nhập phải có ít nhất 3 ký tự.');
      return;
    }
    if (password.length < 6) {
      setError('Mật khẩu phải có ít nhất 6 ký tự.');
      return;
    }
    if (mode === 'register' && displayName.trim().length < 2) {
      setError('Tên hiển thị phải có ít nhất 2 ký tự.');
      return;
    }

    setSubmitting(true);
    try {
      audioManager.unlockAndStartBgm();
      const res =
        mode === 'login'
          ? await api.login(username.trim(), password)
          : await api.register(username.trim(), password, displayName.trim(), avatarKey);
      setStoredToken(res.token);
      audioManager.updateSettings(res.profile.audioSettings);
      onAuthenticated(res.profile);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không thể xác thực.');
    } finally {
      setSubmitting(false);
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
      }}
    >
      <div className="lab-panel" style={{ width: '100%', maxWidth: 460, padding: 26 }}>
        <div style={{ textAlign: 'center', marginBottom: 18 }}>
          <div style={{ fontSize: '0.82rem', fontWeight: 800, letterSpacing: '0.1em', color: '#48c8fa' }}>
            PHIÊN BẢN V2.2 · BỘ BÀI CHUẨN 1V1
          </div>
          <h1 style={{ margin: '6px 0 4px', fontSize: '1.55rem', fontWeight: 900 }}>HÓA HỌC CHIẾN THUẬT</h1>
          <p style={{ margin: 0, fontSize: '0.88rem', color: '#93b4d8' }}>
            Đấu thẻ bài chiến thuật theo lượt &amp; Trắc nghiệm Hóa học THCS
          </p>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8, marginBottom: 18 }}>
          <button
            type="button"
            className={`btn ${mode === 'login' ? 'btn-primary' : 'btn-ghost'}`}
            onClick={() => {
              setMode('login');
              setError(null);
            }}
          >
            Đăng nhập
          </button>
          <button
            type="button"
            className={`btn ${mode === 'register' ? 'btn-primary' : 'btn-ghost'}`}
            onClick={() => {
              setMode('register');
              setError(null);
            }}
          >
            Đăng ký tài khoản
          </button>
        </div>

        {error && (
          <div className="error-banner" role="alert" aria-live="polite">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit}>
          <div className="form-field">
            <label htmlFor="auth-username">Tên đăng nhập (tối thiểu 3 ký tự)</label>
            <input
              id="auth-username"
              name="username"
              type="text"
              autoComplete="username"
              autoCorrect="off"
              autoCapitalize="none"
              spellCheck={false}
              required
              minLength={3}
              value={username}
              onChange={(e) => setUsername(e.target.value)}
            />
          </div>

          <div className="form-field">
            <label htmlFor="auth-password">Mật khẩu (tối thiểu 6 ký tự)</label>
            <input
              id="auth-password"
              name="password"
              type="password"
              autoComplete={mode === 'login' ? 'current-password' : 'new-password'}
              required
              minLength={6}
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </div>

          {mode === 'register' && (
            <>
              <div className="form-field">
                <label htmlFor="auth-displayname">Tên hiển thị trong trận</label>
                <input
                  id="auth-displayname"
                  name="displayName"
                  type="text"
                  autoComplete="nickname"
                  required
                  minLength={2}
                  value={displayName}
                  onChange={(e) => setDisplayName(e.target.value)}
                />
              </div>

              <div className="form-field">
                <label htmlFor="auth-avatar">Ảnh đại diện</label>
                <select
                  id="auth-avatar"
                  name="avatarKey"
                  value={avatarKey}
                  onChange={(e) => setAvatarKey(e.target.value)}
                >
                  <option value="avatar-player">Nhà giả kim Trẻ (Xanh)</option>
                  <option value="avatar-opp">Nhà nghiên cứu Lab (Đỏ)</option>
                </select>
              </div>
            </>
          )}

          <button type="submit" className="btn btn-primary" style={{ width: '100%', marginTop: 6 }} disabled={submitting}>
            {submitting ? 'Đang kết nối...' : mode === 'login' ? 'Đăng nhập vào Phòng Lab' : 'Tạo tài khoản & Bắt đầu'}
          </button>
        </form>

        <div style={{ marginTop: 14, fontSize: '0.78rem', color: '#93b4d8', textAlign: 'center' }}>
          Mô phỏng học tập Hóa học THCS — Không tự thực hiện thí nghiệm ngoài đời thực.
        </div>
      </div>
    </div>
  );
}

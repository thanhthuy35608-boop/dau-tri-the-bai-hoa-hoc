import { useState, type FormEvent } from 'react';
import type { AudioSettingsDto, PlayerProfileDto } from '../types/api';
import { api, ApiError, saveStoredProfile } from '../services/apiClient';
import { audioService } from '../services/audioService';

export function ProfilePage({
  profile,
  onProfileUpdated,
}: {
  profile: PlayerProfileDto;
  onProfileUpdated: (p: PlayerProfileDto) => void;
}) {
  const [displayName, setDisplayName] = useState(profile.displayName);
  const [avatarKey, setAvatarKey] = useState(profile.avatarKey || 'avatar-player');
  const [audioSettings, setAudioSettings] = useState<AudioSettingsDto>(() => audioService.getSettings());
  const [msg, setMsg] = useState<string | null>(null);
  const [audioMsg, setAudioMsg] = useState<string | null>(null);
  const [err, setErr] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const handleSave = async (e: FormEvent) => {
    e.preventDefault();
    setMsg(null);
    setErr(null);
    setBusy(true);
    try {
      const updated = await api.updateProfile(displayName, avatarKey);
      saveStoredProfile(updated);
      onProfileUpdated(updated);
      setMsg('Đã lưu hồ sơ người chơi thành công!');
    } catch (ex) {
      setErr(ex instanceof ApiError ? ex.message : 'Không thể cập nhật hồ sơ.');
    } finally {
      setBusy(false);
    }
  };

  const handleUpdateAudio = async (next: AudioSettingsDto) => {
    setAudioSettings(next);
    audioService.applySettings(next);
    audioService.playSfx('click');
    setAudioMsg(null);
    try {
      const updated = await api.updateAudio(next);
      saveStoredProfile(updated);
      onProfileUpdated(updated);
      setAudioMsg('Đã lưu cài đặt âm thanh.');
    } catch {
      setAudioMsg('Đã lưu cài đặt âm thanh trên trình duyệt.');
    }
  };

  const winRate = profile.matchesPlayed > 0 ? Math.round((profile.wins / profile.matchesPlayed) * 100) : 0;

  return (
    <div className="page-shell">
      <div className="two-col-grid">
        <div className="lab-panel">
          <div className="lab-panel-header">
            <h2 className="section-title">👤 HỒ SƠ NGƯỜI CHƠI</h2>
            <span className="brand-badge">@{profile.username}</span>
          </div>

          {msg && <div className="info-banner">{msg}</div>}
          {err && <div className="error-banner">{err}</div>}

          <form onSubmit={(e) => void handleSave(e)}>
            <div className="form-group">
              <label className="form-label">Tên hiển thị</label>
              <input
                className="form-input"
                value={displayName}
                onChange={(e) => setDisplayName(e.target.value)}
                required
                minLength={2}
                maxLength={32}
              />
            </div>

            <div className="form-group">
              <label className="form-label">Ảnh đại diện</label>
              <div style={{ display: 'flex', gap: 12 }}>
                {['avatar-player', 'avatar-opponent'].map((key) => (
                  <button
                    key={key}
                    type="button"
                    className={`btn ${avatarKey === key ? 'btn-primary' : 'btn-ghost'}`}
                    onClick={() => setAvatarKey(key)}
                  >
                    <img src={`/assets/arena/${key}.png`} alt={key} width={36} height={36} style={{ borderRadius: 6 }} />
                    {key === 'avatar-player' ? 'Hóa học Xanh' : 'Hóa học Đỏ'}
                  </button>
                ))}
              </div>
            </div>

            <button type="submit" className="btn btn-primary" disabled={busy}>
              {busy ? 'Đang lưu...' : '💾 Cập nhật Hồ sơ'}
            </button>
          </form>
        </div>

        <div className="lab-panel">
          <h2 className="section-title" style={{ marginBottom: 14 }}>
            🏅 CẤP BẬC & THỐNG KÊ THÀNH TÍCH
          </h2>
          <div className="stat-grid" style={{ gridTemplateColumns: 'repeat(2, 1fr)' }}>
            <div className="stat-tile">
              <div className="stat-value" style={{ color: 'var(--hud-rank-gold)' }}>
                {profile.rankTier}
              </div>
              <div className="stat-label">Rating: {profile.rating} MMR</div>
            </div>
            <div className="stat-tile">
              <div className="stat-value" style={{ color: 'var(--cat-spell)' }}>
                {winRate}%
              </div>
              <div className="stat-label">
                Tỷ lệ thắng ({profile.wins}W / {profile.losses}L / {profile.draws}D)
              </div>
            </div>
            <div className="stat-tile">
              <div className="stat-value">{profile.matchesPlayed}</div>
              <div className="stat-label">Tổng số trận</div>
            </div>
            <div className="stat-tile">
              <div className="stat-value" style={{ color: 'var(--cat-challenge)' }}>
                {profile.challengesCorrect}/{profile.challengesTotal}
              </div>
              <div className="stat-label">Câu Thử Thách đúng</div>
            </div>
          </div>

          <div className="safety-banner" style={{ marginTop: 16 }}>
            Quy định công bằng: Cấp bậc chỉ dùng ghép trận & bảng xếp hạng, không cộng chỉ số ATK/DEF/LP.
          </div>
        </div>
      </div>

      {/* Cài đặt âm thanh BGM & SFX lưu bền vững */}
      <div className="lab-panel" style={{ marginTop: 18 }}>
        <div className="lab-panel-header">
          <h2 className="section-title">🔊 CÀI ĐẶT ÂM THANH (BGM & SFX)</h2>
          {audioMsg && <span style={{ fontSize: 12, color: 'var(--cat-spell)', fontWeight: 700 }}>{audioMsg}</span>}
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 14, flexWrap: 'wrap' }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13.5, fontWeight: 600 }}>
              <input
                type="checkbox"
                checked={audioSettings.bgmEnabled}
                onChange={(e) => void handleUpdateAudio({ ...audioSettings, bgmEnabled: e.target.checked })}
              />
              Nhạc nền phòng thí nghiệm (BGM)
            </label>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              <input
                type="range"
                min={0}
                max={1}
                step={0.05}
                value={audioSettings.bgmVolume}
                onChange={(e) => void handleUpdateAudio({ ...audioSettings, bgmVolume: Number(e.target.value) })}
              />
              <span style={{ fontFamily: 'var(--font-mono)', fontSize: 12, minWidth: 38 }}>
                {Math.round(audioSettings.bgmVolume * 100)}%
              </span>
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 14, flexWrap: 'wrap' }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13.5, fontWeight: 600 }}>
              <input
                type="checkbox"
                checked={audioSettings.sfxEnabled}
                onChange={(e) => void handleUpdateAudio({ ...audioSettings, sfxEnabled: e.target.checked })}
              />
              Hiệu ứng âm thanh ra bài / tổng hợp / giao chiến / trừ LP (SFX)
            </label>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              <input
                type="range"
                min={0}
                max={1}
                step={0.05}
                value={audioSettings.sfxVolume}
                onChange={(e) => void handleUpdateAudio({ ...audioSettings, sfxVolume: Number(e.target.value) })}
              />
              <span style={{ fontFamily: 'var(--font-mono)', fontSize: 12, minWidth: 38 }}>
                {Math.round(audioSettings.sfxVolume * 100)}%
              </span>
            </div>
          </div>

          <div style={{ borderTop: '1px solid rgba(72,200,250,0.18)', paddingTop: 10 }}>
            <div style={{ fontSize: 11, fontWeight: 700, color: 'var(--card-meta-muted)', marginBottom: 8 }}>
              NGHE THỬ HIỆU ỨNG ÂM THANH
            </div>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8 }}>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playAttackClash(700, 0, true)}>
                🔥 Giao chiến
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playSfx('cardPlace')}>
                🃏 Ra bài
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playSfx('synthesize')}>
                ⚗️ Tổng hợp
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playLpDrain(800)}>
                📉 Trừ LP
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playSfx('lpHeal')}>
                💚 Hồi LP
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

import { useState } from 'react';
import type { AudioSettingsDto } from '../types/api';
import { api, saveStoredProfile } from '../services/apiClient';
import { audioService } from '../services/audioService';

export function SettingsPauseModal({
  open,
  inMatch = false,
  canPauseClock = false,
  isPaused = false,
  onTogglePause,
  onSaveMatch,
  onSurrender,
  onClose,
}: {
  open: boolean;
  inMatch?: boolean;
  canPauseClock?: boolean;
  isPaused?: boolean;
  onTogglePause?: (paused: boolean) => Promise<void>;
  onSaveMatch?: (saveName: string) => Promise<void>;
  onSurrender?: () => Promise<void>;
  onClose: () => void;
}) {
  const [settings, setSettings] = useState<AudioSettingsDto>(() => audioService.getSettings());
  const [saveName, setSaveName] = useState('');
  const [statusMsg, setStatusMsg] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  if (!open) return null;

  const updateAudio = async (next: AudioSettingsDto) => {
    setSettings(next);
    audioService.applySettings(next);
    audioService.playSfx('click');
    try {
      const updated = await api.updateAudio(next);
      saveStoredProfile(updated);
    } catch {
      // Giữ bền vững trong localStorage ngay cả khi chưa đăng nhập
    }
  };

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div className="modal-box" style={{ maxWidth: 620 }} onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3 className="section-title">{inMatch ? '⚙ TẠM DỪNG & CÀI ĐẶT TRẬN ĐẤU' : '🔊 CÀI ĐẶT ÂM THANH & HƯỚNG DẪN'}</h3>
          <button className="btn btn-ghost btn-sm" onClick={onClose}>
            ✕ Đóng
          </button>
        </div>

        {statusMsg && <div className="info-banner">{statusMsg}</div>}

        {inMatch && (
          <div className="lab-panel" style={{ marginBottom: 14, padding: 14 }}>
            <div className="form-label" style={{ marginBottom: 8 }}>
              Điều khiển Trận đấu
            </div>
            {canPauseClock ? (
              <p className="muted-text" style={{ marginBottom: 10 }}>
                Chế độ Luyện tập AI hỗ trợ tạm dừng đồng hồ trận & đồng hồ lượt.
              </p>
            ) : (
              <p className="muted-text" style={{ marginBottom: 10 }}>
                Trận Online 1v1: mở bảng cài đặt <strong>không dừng đồng hồ server</strong> để đảm bảo công bằng.
              </p>
            )}

            <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap', marginBottom: 12 }}>
              {canPauseClock && onTogglePause && (
                <button
                  className="btn btn-gold btn-sm"
                  disabled={busy}
                  onClick={async () => {
                    setBusy(true);
                    try {
                      await onTogglePause(!isPaused);
                      setStatusMsg(!isPaused ? 'Đã tạm dừng đồng hồ trận AI.' : 'Đã tiếp tục trận đấu.');
                    } finally {
                      setBusy(false);
                    }
                  }}
                >
                  {isPaused ? '▶ Tiếp tục trận' : '⏸ Tạm dừng đồng hồ'}
                </button>
              )}

              {onSurrender && (
                <button
                  className="btn btn-danger btn-sm"
                  disabled={busy}
                  onClick={async () => {
                    setBusy(true);
                    try {
                      await onSurrender();
                      onClose();
                    } finally {
                      setBusy(false);
                    }
                  }}
                >
                  🏳 Đầu hàng trận này
                </button>
              )}
            </div>

            {onSaveMatch && (
              <div style={{ display: 'flex', gap: 8 }}>
                <input
                  className="form-input"
                  style={{ flex: 1 }}
                  placeholder="Tên bản lưu (vd: Trước combo Fe2O3)..."
                  value={saveName}
                  onChange={(e) => setSaveName(e.target.value)}
                />
                <button
                  className="btn btn-success btn-sm"
                  disabled={busy}
                  onClick={async () => {
                    setBusy(true);
                    try {
                      await onSaveMatch(saveName.trim() || `Bản lưu ${new Date().toLocaleTimeString('vi-VN')}`);
                      setStatusMsg('Đã lưu 100% trạng thái ván đấu!');
                      setSaveName('');
                    } finally {
                      setBusy(false);
                    }
                  }}
                >
                  💾 Lưu
                </button>
              </div>
            )}
          </div>
        )}

        <div className="lab-panel" style={{ marginBottom: 14, padding: 14 }}>
          <div className="form-label" style={{ marginBottom: 10 }}>
            Âm thanh BGM & SFX (Lưu bền vững sau khi tắt mở lại)
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 10 }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13 }}>
              <input
                type="checkbox"
                checked={settings.bgmEnabled}
                onChange={(e) => void updateAudio({ ...settings, bgmEnabled: e.target.checked })}
              />
              Nhạc nền phòng thí nghiệm (BGM)
            </label>
            <input
              type="range"
              min={0}
              max={1}
              step={0.05}
              value={settings.bgmVolume}
              onChange={(e) => void updateAudio({ ...settings, bgmVolume: Number(e.target.value) })}
            />
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 12 }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13 }}>
              <input
                type="checkbox"
                checked={settings.sfxEnabled}
                onChange={(e) => void updateAudio({ ...settings, sfxEnabled: e.target.checked })}
              />
              Hiệu ứng âm thanh đánh bài / tổng hợp / trừ LP (SFX)
            </label>
            <input
              type="range"
              min={0}
              max={1}
              step={0.05}
              value={settings.sfxVolume}
              onChange={(e) => void updateAudio({ ...settings, sfxVolume: Number(e.target.value) })}
            />
          </div>

          <div style={{ borderTop: '1px solid rgba(72,200,250,0.18)', paddingTop: 10 }}>
            <div style={{ fontSize: 11, fontWeight: 700, color: 'var(--card-meta-muted)', marginBottom: 8 }}>
              NGHE THỬ HIỆU ỨNG ÂM THANH (SFX)
            </div>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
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
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playSfx('trapTrigger')}>
                ⚡ Bẫy lật
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playSfx('acidSizzle')}>
                🧪 Axit xèo
              </button>
            </div>
          </div>
        </div>

        <div className="lab-panel" style={{ padding: 14, fontSize: 12.5, lineHeight: 1.55 }}>
          <div className="form-label" style={{ marginBottom: 6, color: 'var(--hud-rank-gold)' }}>
            Tóm tắt Luật chuẩn V2.2 (93 loại thẻ)
          </div>
          • <strong>41 Main Deck + 66 Extra Deck + 1 lá Thử Thách cố định</strong> (dùng tối đa 5 lần/trận, mở 1/52 câu hỏi, đúng +300 LP).<br />
          • 4.000 LP (tối đa 5.000), 30 phút/trận, 60 giây/lượt; khung Tổng hợp chỉ lọc hợp chất tạo được từ Nguyên tố hiện có.<br />
          • <strong>3 ô Nguyên tố/Hợp chất + 5 ô Bài phép/Bẫy</strong>; tấn công tối đa <strong>1 lần/lượt</strong> (banner 4s); lá thế Thủ đặt <strong>úp bài</strong>.<br />
          • Thi đấu AI: AI đặt bài chờ <strong>5 giây</strong> rồi mới tấn công (2 cấp độ: AI Cơ bản & Thử thách AI).
        </div>
      </div>
    </div>
  );
}

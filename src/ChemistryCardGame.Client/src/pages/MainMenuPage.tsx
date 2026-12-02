import { useNavigate } from 'react-router-dom';
import type { PlayerProfileDto } from '../types/api';
import { audioService } from '../services/audioService';

export function MainMenuPage({ profile }: { profile: PlayerProfileDto }) {
  const navigate = useNavigate();

  const go = (path: string) => {
    audioService.startBgmOnInteraction();
    audioService.playSfx('click');
    navigate(path);
  };

  return (
    <div className="home-lab-canvas">
      <div className="page-shell home-shell">
        <div className="hero-grid home-hero-grid">
          {/* LEFT GLASS HERO PANEL */}
          <div className="home-glass-panel">
            <div>
              <h1 className="home-welcome-title" style={{ marginTop: 0 }}>
                CHÀO MỪNG, {profile.displayName.toUpperCase()}!
              </h1>
            </div>

            <div className="home-stat-grid">
              <div className="home-stat-box">
                <div className="home-stat-val gold">{profile.rating}</div>
                <div className="home-stat-lbl">{profile.rankTier}</div>
              </div>
              <div className="home-stat-box">
                <div className="home-stat-val cyan">{profile.matchesPlayed}</div>
                <div className="home-stat-lbl">TRẬN ĐÃ ĐẤU</div>
              </div>
              <div className="home-stat-box">
                <div className="home-stat-val green">{profile.wins}</div>
                <div className="home-stat-lbl">CHIẾN THẮNG</div>
              </div>
            </div>

            <div className="home-actions-row">
              <button className="btn home-btn-blue" onClick={() => go('/dau-tri-the-bai-hoa-hoc/bo-bai')}>
                📘 Bộ bài & Thư viện
              </button>
              <button className="btn home-btn-dark" onClick={() => go('/dau-tri-the-bai-hoa-hoc/huong-dan')}>
                📖 Hướng dẫn chơi
              </button>
              <button className="btn home-btn-dark" onClick={() => go('/dau-tri-the-bai-hoa-hoc/xep-hang')}>
                🏆 Xếp hạng & Lịch sử trận
              </button>
              <button className="btn home-btn-dark" onClick={() => go('/dau-tri-the-bai-hoa-hoc/ho-so')}>
                👤 Hồ sơ & Cài đặt
              </button>
            </div>

            <div className="home-safety-note">
              ⚠ Cấp bậc chỉ dùng để ghép trận và thể hiện thành tích — tuyệt đối không tăng ATK, DEF hay LP. Không tự
              làm thí nghiệm với Na, Cl₂, axit.
            </div>
          </div>

          {/* RIGHT GLASS MODE SELECTOR PANEL (3 Neon Glow Cards) */}
          <div className="home-glass-panel home-modes-panel">
            <div>
              <h2 className="home-modes-heading">CHỌN CHẾ ĐỘ ĐẤU</h2>
              <p className="home-modes-sub">
                Tất cả 3 chế độ dùng chung 1 lõi luật V2.2 và đủ 93 loại thẻ (41 Main + 66 Extra + Thử Thách 5 lần).
              </p>
            </div>

            <div className="mode-cards">
              <button className="home-mode-card neon-cyan" onClick={() => go('/dau-tri-the-bai-hoa-hoc/dau-nhanh')}>
                <div>
                  <div className="home-mode-title cyan">⚡ ĐẤU NHANH 1V1 ONLINE</div>
                  <div className="home-mode-desc">
                    Ghép trận theo Rating/Rank, tự động mở rộng biên độ theo thời gian chờ.
                  </div>
                </div>
                <span className="home-mode-arrow">→</span>
              </button>

              <button className="home-mode-card neon-purple" onClick={() => go('/dau-tri-the-bai-hoa-hoc/phong-rieng')}>
                <div>
                  <div className="home-mode-title purple">🔑 PHÒNG RIÊNG (MÃ PHÒNG 6 KÝ TỰ)</div>
                  <div className="home-mode-desc">
                    Tạo phòng nhận mã chia sẻ bạn bè, xác nhận Sẵn sàng (Ready) để vào trận thời gian thực.
                  </div>
                </div>
                <span className="home-mode-arrow">→</span>
              </button>

              <button className="home-mode-card neon-green" onClick={() => go('/dau-tri-the-bai-hoa-hoc/luyen-ai')}>
                <div>
                  <div className="home-mode-title green">🤖 LUYỆN TẬP VỚI AI (EASY / HARD)</div>
                  <div className="home-mode-desc">
                    Thực hành combo tổng hợp hợp chất với AI Cơ bản hoặc Thử thách AI.
                  </div>
                </div>
                <span className="home-mode-arrow">→</span>
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

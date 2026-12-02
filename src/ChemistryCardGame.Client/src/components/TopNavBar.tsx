import { Link, useLocation } from 'react-router-dom';
import type { PlayerProfileDto } from '../types/api';

export function TopNavBar({
  profile,
  onOpenSettings,
  onLogout,
}: {
  profile: PlayerProfileDto;
  onOpenSettings: () => void;
  onLogout: () => void;
}) {
  const { pathname } = useLocation();
  const base = '/dau-tri-the-bai-hoa-hoc';
  const isActive = (p: string) => (pathname === p ? 'nav-link active' : 'nav-link');

  return (
    <header className="top-nav">
      <Link to={base} className="brand-link">
        <img src="/assets/arena/emblem-atom-deck.svg" alt="" width={26} height={26} />
        <span>ĐẤU TRÍ THẺ BÀI HÓA HỌC</span>
      </Link>

      <nav className="nav-links">
        <Link to={base} className={isActive(base)}>
          Trang chủ
        </Link>
        <Link to={`${base}/dau-nhanh`} className={isActive(`${base}/dau-nhanh`)}>
          Đấu nhanh
        </Link>
        <Link to={`${base}/phong-rieng`} className={isActive(`${base}/phong-rieng`)}>
          Phòng riêng
        </Link>
        <Link to={`${base}/luyen-ai`} className={isActive(`${base}/luyen-ai`)}>
          Luyện AI & Lưu
        </Link>
        <Link to={`${base}/bo-bai`} className={isActive(`${base}/bo-bai`)}>
          Bộ bài & Thẻ
        </Link>
        <Link to={`${base}/huong-dan`} className={isActive(`${base}/huong-dan`)}>
          Hướng dẫn
        </Link>
        <Link to={`${base}/xep-hang`} className={isActive(`${base}/xep-hang`)}>
          BXH & Lịch sử
        </Link>
      </nav>

      <div className="nav-user">
        <Link to={`${base}/ho-so`} className="user-pill" title="Xem và sửa hồ sơ">
          <img src={`/assets/arena/${profile.avatarKey || 'avatar-player'}.png`} alt={profile.displayName} />
          <div>
            <div style={{ fontWeight: 700, lineHeight: 1.1 }}>{profile.displayName}</div>
            <div className="rank-chip">
              ★ {profile.rankTier} ({profile.rating})
            </div>
          </div>
        </Link>
        <button className="btn btn-ghost btn-sm" onClick={onOpenSettings} title="Cài đặt âm thanh & Luật">
          🔊
        </button>
        <button className="btn btn-ghost btn-sm" onClick={onLogout}>
          Đăng xuất
        </button>
      </div>
    </header>
  );
}

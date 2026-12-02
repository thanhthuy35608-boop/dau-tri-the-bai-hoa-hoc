import { useEffect } from 'react';
import type { CombatClashDto } from '../types/api';

/**
 * Thông báo giao chiến điện ảnh kiểu đấu bài (2 lá thẻ + luồng lửa TẤN CÔNG! + số LP bị trừ & LP còn lại).
 */
export function CombatClashOverlay({
  clash,
  onClose,
}: {
  clash: CombatClashDto | null;
  onClose: () => void;
}) {
  useEffect(() => {
    if (!clash) return;
    const t = window.setTimeout(() => {
      onClose();
    }, 4000);
    return () => window.clearTimeout(t);
  }, [clash, onClose]);

  if (!clash) return null;

  const isRebound = clash.damageToAttackerLp > 0 && clash.damageToDefenderLp === 0;
  const attackerDealsText =
    clash.damageToDefenderLp > 0
      ? `-${clash.damageToDefenderLp.toLocaleString('vi-VN')}`
      : `ATK ${clash.attackerCard.effectiveStat}`;

  const attackerSubText =
    clash.damageToDefenderLp > 0
      ? `Gây ${clash.damageToDefenderLp.toLocaleString('vi-VN')} sát thương LP`
      : clash.damageToAttackerLp > 0
      ? `Bị phản -${clash.damageToAttackerLp.toLocaleString('vi-VN')} LP`
      : clash.attackerDestroyed
      ? 'Hòa chỉ số · Vào Mộ'
      : 'Không xuyên qua thủ';

  const defenderDamageLabel =
    clash.damageToDefenderLp > 0
      ? `-${clash.damageToDefenderLp.toLocaleString('vi-VN')}`
      : clash.damageToAttackerLp > 0
      ? `PHẢN -${clash.damageToAttackerLp.toLocaleString('vi-VN')}`
      : clash.defenderDestroyed
      ? 'HỦY'
      : 'CHẶN 0';

  const defenderSubText =
    clash.damageToDefenderLp > 0
      ? `Còn ${clash.defenderRemainingLp.toLocaleString('vi-VN')} LP`
      : clash.damageToAttackerLp > 0
      ? `${clash.defenderCard.statLabel} ${clash.defenderCard.effectiveStat} · Thủ vững`
      : `Còn ${clash.defenderRemainingLp.toLocaleString('vi-VN')} LP`;

  return (
    <div className="clash-backdrop" onClick={onClose} role="dialog" aria-label="Thông báo tấn công">
      <div className="clash-banner-stage" onClick={(e) => e.stopPropagation()}>
        {/* Luồng năng lượng lửa & sét chạy ngang giữa 2 lá bài */}
        <div className={`clash-energy-beam ${isRebound ? 'rebound' : ''}`} />
        <div className="clash-sparks" />

        <div className="clash-cards-row">
          {/* LÁ TẤN CÔNG (TRÁI — HÀO QUANG XANH DƯƠNG + VIỀN ÁNH SÁNG) */}
          <div className={`clash-card attacker ${clash.attackerDestroyed ? 'card-shattered' : ''}`}>
            <div className="clash-card-top">
              <div className="clash-card-formula">{clash.attackerCard.formula}</div>
              <div className="clash-card-name">{clash.attackerCard.name}</div>
            </div>
            <div className="clash-card-art">
              <img src={clash.attackerCard.artworkPath} alt={clash.attackerCard.name} />
              <span className="clash-stat-chip atk">
                {clash.attackerCard.statLabel} {clash.attackerCard.effectiveStat}
              </span>
            </div>
            <div className="clash-card-footer attacker-foot">
              <div className="clash-big-num">
                <span className="clash-icon-sword">⚔️</span>
                <span>{attackerDealsText}</span>
              </div>
              <div className="clash-sub-caption">{attackerSubText}</div>
            </div>
          </div>

          {/* CHỮ "TẤN CÔNG! »»" Ở GIỮA RỰC LỬA */}
          <div className="clash-center-headline">
            <div className={`clash-title-text ${isRebound ? 'rebound' : ''}`}>
              <span>{clash.headlineVi}</span>
              <span className="clash-chevrons">»»</span>
            </div>
            <div className="clash-owner-vs">
              {clash.attackerPlayerName} ⚔ {clash.defenderPlayerName}
            </div>
          </div>

          {/* LÁ PHÒNG THỦ / ĐỐI THỦ (PHẢI — HÀO QUANG TÍM ĐỎ + TRỪ LP) */}
          <div
            className={`clash-card defender ${clash.damageToDefenderLp > 0 ? 'hit-shake' : ''} ${
              clash.defenderDestroyed ? 'card-shattered' : ''
            }`}
          >
            <div className="clash-card-top">
              <div className="clash-card-formula">
                {clash.defenderCard.isPlayerAvatar ? clash.defenderCard.name : clash.defenderCard.formula}
              </div>
              <div className="clash-card-name">
                {clash.defenderCard.isPlayerAvatar ? 'Tấn công trực tiếp' : clash.defenderCard.name}
              </div>
            </div>
            <div className="clash-card-art">
              <img src={clash.defenderCard.artworkPath} alt={clash.defenderCard.name} />
              {!clash.defenderCard.isPlayerAvatar && (
                <span className="clash-stat-chip def">
                  {clash.defenderCard.statLabel} {clash.defenderCard.effectiveStat}
                </span>
              )}
              {clash.defenderDestroyed && <span className="clash-destroyed-ribbon">ĐÃ HỦY</span>}
            </div>
            <div className="clash-card-footer defender-foot">
              <div className={`clash-big-num ${clash.damageToDefenderLp > 0 ? 'lp-loss' : 'lp-block'}`}>
                <span className="clash-icon-heart">{clash.damageToDefenderLp > 0 ? '❤️' : '🛡️'}</span>
                <span>{defenderDamageLabel}</span>
              </div>
              <div className="clash-sub-caption">{defenderSubText}</div>
            </div>
          </div>
        </div>

        {/* Tóm tắt chi tiết phép tính giao chiến + thanh đếm 4 giây */}
        <div className="clash-summary-pill">
          <span>{clash.summaryVi}</span>
          <button type="button" className="clash-skip-btn" onClick={onClose}>
            Đóng ✕
          </button>
          <div className="clash-timer-bar" />
        </div>
      </div>
    </div>
  );
}

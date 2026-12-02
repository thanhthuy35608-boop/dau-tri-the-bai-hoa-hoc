import type { CSSProperties } from 'react';
import type { CardCategory, CardDefinitionDto, CardGraphicTier, CardInstanceViewDto } from '../types/api';
import { audioService } from '../services/audioService';

export function getCategoryColor(cat: CardCategory): string {
  switch (cat) {
    case 'Element':
      return 'var(--cat-element)';
    case 'Compound':
      return 'var(--cat-compound)';
    case 'Spell':
      return 'var(--cat-spell)';
    case 'Trap':
      return 'var(--cat-trap)';
    case 'Balance':
      return 'var(--cat-balance)';
    case 'Challenge':
      return 'var(--cat-challenge)';
  }
}

export function getTierColor(tier: CardGraphicTier): string {
  switch (tier) {
    case 'Bronze':
      return 'var(--tier-bronze)';
    case 'Silver':
      return 'var(--tier-silver)';
    case 'Gold':
      return 'var(--tier-gold)';
  }
}

export function getTierRoman(tier: CardGraphicTier): string {
  switch (tier) {
    case 'Bronze':
      return 'I';
    case 'Silver':
      return 'II';
    case 'Gold':
      return 'III';
  }
}

function getHandViaColor(cat: CardCategory, formula: string): string {
  if (cat === 'Element' && formula === 'O') return '#ffebb4';
  switch (cat) {
    case 'Element':
      return '#e1f5ff';
    case 'Compound':
      return '#e7d9ff';
    case 'Spell':
      return '#e3f3c4';
    case 'Trap':
      return '#ffd9ef';
    case 'Balance':
      return '#d8f5c5';
    case 'Challenge':
      return '#f4d9ff';
  }
}

export function ChemCardFull({
  card,
  quantityBadge,
  modalSize = false,
  onClick,
}: {
  card: CardDefinitionDto;
  quantityBadge?: number;
  modalSize?: boolean;
  onClick?: () => void;
}) {
  const style = {
    '--accent-color': getCategoryColor(card.category),
    '--tier-color': getTierColor(card.graphicTier),
  } as CSSProperties;

  const isCombatCard = card.category === 'Element' || card.category === 'Compound';

  return (
    <div
      className={`chem-card-full ${modalSize ? 'modal-size' : ''}`}
      style={style}
      onClick={onClick}
      role={onClick ? 'button' : undefined}
      tabIndex={onClick ? 0 : undefined}
    >
      <div className="cc-header">
        <div className="cc-tier-badge" title="Cấp viền đồ họa (không cộng chỉ số)">
          {getTierRoman(card.graphicTier)}
        </div>
        <div className="cc-title">{card.name}</div>
        <div className="cc-formula-box">{card.formula}</div>
      </div>

      <div className="cc-art-frame">
        <img src={card.artworkPath} alt={card.name} loading="lazy" />
        {quantityBadge !== undefined && quantityBadge > 0 && (
          <span className="cc-qty-pill">×{quantityBadge}</span>
        )}
      </div>

      <div className="cc-stat-bar">
        <span className="cc-cat-label">{card.categoryLabelVi}</span>
        <span className="cc-atkdef">
          {isCombatCard ? `ATK ${card.baseAtk} · DEF ${card.baseDef}` : card.topic}
        </span>
      </div>

      <div className="cc-ivory-box">
        <div className="cc-ivory-head">HIỆU ỨNG · THEO EXCEL</div>
        <div className="cc-ivory-effect">{card.effectText || 'Không có hiệu ứng đặc biệt.'}</div>
        <div className="cc-ivory-sub">KIẾN THỨC THCS</div>
        <div className="cc-ivory-know">{card.knowledgeText}</div>
      </div>

      <div className="cc-footer">
        <span className="cc-code">{card.cardCode}</span>
        <span className="cc-meta">
          STT {String(card.sourceCardId).padStart(3, '0')} · {card.isInStandardDeck ? 'CHUẨN 1V1' : 'MỞ RỘNG'}
        </span>
      </div>
    </div>
  );
}

export function HandMiniCard({
  card,
  selected,
  onClick,
  onInspect,
}: {
  card: CardInstanceViewDto;
  selected: boolean;
  onClick: () => void;
  onInspect?: () => void;
}) {
  const style = {
    '--accent-color': card.category === 'Element' && card.formula === 'O' ? '#ffb64c' : getCategoryColor(card.category),
    '--hand-via': getHandViaColor(card.category, card.formula),
  } as CSSProperties;

  const statLine =
    card.category === 'Element' || card.category === 'Compound'
      ? `ATK ${card.effectiveAtk} · DEF ${card.effectiveDef}`
      : card.category === 'Challenge'
      ? '20 GIÂY · +300 LP'
      : card.category === 'Balance'
      ? 'HỢP CHẤT PHỨC TẠP'
      : card.category === 'Spell'
      ? 'BÀI PHÉP'
      : 'BÀI BẪY (ÚP)';

  const subLine =
    card.category === 'Balance'
      ? 'Bù nguyên tử còn thiếu'
      : card.category === 'Challenge'
      ? 'Đúng: hồi LP ≤ 5.000'
      : card.formula;

  return (
    <div
      className={`hand-mini-card ${selected ? 'selected' : ''}`}
      style={style}
      onMouseEnter={() => audioService.playSfx('cardHover')}
      onClick={() => {
        audioService.playSfx('cardSelect');
        onClick();
      }}
      onContextMenu={(e) => {
        if (onInspect) {
          e.preventDefault();
          onInspect();
        }
      }}
      title={`${card.name} (${card.formula}) — Nhấp chuột phải để xem chi tiết`}
    >
      <div className="hmc-name">{card.name}</div>
      <div className="hmc-art">
        <img src={card.artworkPath} alt={card.name} />
        <span className="hmc-symbol">{card.formula}</span>
      </div>
      <div className="hmc-stats">{statLine}</div>
      <div className="hmc-sub">{subLine}</div>
    </div>
  );
}

export function FieldMonsterCard({
  card,
  selected,
  targetable,
  onClick,
  onInspect,
}: {
  card: CardInstanceViewDto;
  selected: boolean;
  targetable: boolean;
  onClick: () => void;
  onInspect?: () => void;
}) {
  // Lá phòng thủ úp của ĐỐI THỦ (server trả về cardCode === 'HIDDEN' -> tuyệt đối giấu thông tin)
  if (card.isFaceDown && card.cardCode === 'HIDDEN') {
    return (
      <div
        className={`field-card face-down-defense ${targetable ? 'targetable' : ''}`}
        onClick={onClick}
        title={targetable ? 'Nhấn để tấn công lá phòng thủ đang úp này!' : 'Lá phòng thủ đang úp (chưa lộ danh tính)'}
      >
        <div className="fc-facedown-frame">
          <span className="fc-facedown-badge">🛡️ THỦ · ÚP</span>
          <img src="/assets/arena/emblem-atom-deck.svg" alt="Bài úp" className="fc-facedown-emblem" />
          <span className="fc-facedown-q">???</span>
          <span className="fc-facedown-sub">Chưa lật bài</span>
        </div>
      </div>
    );
  }

  const style = {
    '--accent-color': getCategoryColor(card.category),
  } as CSSProperties;

  return (
    <div
      className={`field-card ${card.position === 'Defense' ? 'defense-pose' : ''} ${
        card.isFaceDown ? 'own-facedown' : ''
      } ${selected ? 'selected' : ''} ${
        targetable ? 'targetable' : ''
      } ${card.hasAttackedThisTurn || card.cannotAttackNextTurn ? 'exhausted' : ''}`}
      style={style}
      onClick={onClick}
      onContextMenu={(e) => {
        if (onInspect) {
          e.preventDefault();
          onInspect();
        }
      }}
      title={`${card.name} (${card.formula})${card.isFaceDown ? ' [ĐANG ÚP — ĐỐI THỦ KHÔNG THẤY]' : ''} | ATK ${
        card.effectiveAtk
      } / DEF ${card.effectiveDef}${card.activeModifiers.length ? ' | ' + card.activeModifiers.join(', ') : ''}`}
    >
      <div className="fc-top">
        <span className="fc-formula">{card.formula}</span>
        <span className={`fc-pos-badge ${card.position === 'Attack' ? 'atk' : 'def'}`}>
          {card.position === 'Attack' ? 'CÔNG' : card.isFaceDown ? '🔒 ÚP' : 'THỦ'}
        </span>
      </div>

      <div className="fc-art">
        <img src={card.artworkPath} alt={card.name} />
        {card.isFaceDown && <span className="fc-own-hidden-tag">ÚP · THỦ</span>}
      </div>

      {card.activeModifiers.length > 0 && (
        <span className="fc-mod-dot">★{card.activeModifiers.length}</span>
      )}

      <div className="fc-stats">
        <span style={{ color: '#ffb4b0' }}>A:{card.effectiveAtk}</span>
        <span style={{ color: '#9ee7ff' }}>D:{card.effectiveDef}</span>
      </div>
    </div>
  );
}

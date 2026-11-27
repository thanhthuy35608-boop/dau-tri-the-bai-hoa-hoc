import type { CardCategory, CardData, CardInstanceView } from '../types/game';

export const CATEGORY_LABELS: Record<CardCategory, string> = {
  Element: 'NGUYÊN TỐ',
  Compound: 'HỢP CHẤT',
  Spell: 'BÀI PHÉP',
  Trap: 'BÀI BẪY',
  Balance: 'CÂN BẰNG',
  Challenge: 'THỬ THÁCH',
};

export const CATEGORY_COLORS: Record<CardCategory, string> = {
  Element: '#2563eb',
  Compound: '#6634a5',
  Spell: '#16a34a',
  Trap: '#db2777',
  Balance: '#14b8a6',
  Challenge: '#eab308',
};

interface CardCatalogTileProps {
  card: CardData;
  copyCode: string;
  onSelect: () => void;
}

export function CardCatalogTile({ card, copyCode, onSelect }: CardCatalogTileProps) {
  const catColor = CATEGORY_COLORS[card.category];
  return (
    <div
      className={`chem-card tier-${card.borderTier} selectable`}
      onClick={onSelect}
      role="button"
      tabIndex={0}
      onKeyDown={(e) => {
        if (e.key === 'Enter' || e.key === ' ') {
          e.preventDefault();
          onSelect();
        }
      }}
    >
      <div className="chem-card-header">
        <span className="chem-card-tier" style={{ color: card.borderTier === 'III' ? '#facc15' : card.borderTier === 'II' ? '#cbd5e1' : '#d99a69' }}>
          {card.borderTier}
        </span>
        <span className="chem-card-name" title={card.name}>
          {card.name}
        </span>
        <span className="chem-card-symbol">{card.symbol}</span>
      </div>

      <div className="chem-card-art">
        {card.isStandard ? (
          <img src={card.artworkPath} alt={card.name} loading="lazy" />
        ) : (
          <div style={{ textAlign: 'center', padding: 8 }}>
            <div style={{ fontSize: '1.8rem', fontWeight: 900, color: '#48c8fa' }}>{card.symbol}</div>
            <div style={{ fontSize: '0.72rem', color: '#93b4d8', marginTop: 4 }}>Thẻ dự phòng</div>
          </div>
        )}
      </div>

      <div className="chem-card-stats">
        <span style={{ color: catColor, fontWeight: 900 }}>{CATEGORY_LABELS[card.category]}</span>
        {card.category === 'Element' || card.category === 'Compound' ? (
          <span>
            ATK {card.atk} · DEF {card.def}
          </span>
        ) : (
          <span style={{ color: '#93b4d8' }}>THEO HIỆU ỨNG</span>
        )}
      </div>

      <div className="chem-card-panel">
        <div style={{ fontWeight: 800, fontSize: '0.62rem', color: '#496075', marginBottom: 2 }}>
          HIỆU ỨNG · CHUẨN EXCEL V2.2
        </div>
        <div style={{ display: '-webkit-box', WebkitLineClamp: 3, WebkitBoxOrient: 'vertical', overflow: 'hidden' }}>
          {card.effectText}
        </div>
      </div>

      <div className="chem-card-footer">
        <span>{copyCode}</span>
        <span>MÃ GỐC {String(card.originalCode).padStart(2, '0')} · V2.2</span>
      </div>
    </div>
  );
}

interface CompactBattleCardProps {
  card: CardInstanceView;
  selected?: boolean;
  onClick?: () => void;
  compactText?: string;
}

export function CompactBattleCard({ card, selected, onClick, compactText }: CompactBattleCardProps) {
  if (!card.isRevealed || card.cardId === 'HIDDEN') {
    return (
      <div
        className="chem-card tier-I"
        style={{
          background: 'linear-gradient(135deg, #0d1d42 0%, #1b1448 100%)',
          borderColor: '#6634a5',
          alignItems: 'center',
          justifyContent: 'center',
        }}
      >
        <div style={{ fontSize: '1.6rem', color: '#a855f7' }}>⚛</div>
        <div style={{ fontSize: '0.68rem', color: '#cbd5e1', fontWeight: 700 }}>ÚP</div>
      </div>
    );
  }

  const catColor = CATEGORY_COLORS[card.category] ?? '#48c8fa';
  return (
    <div
      className={`chem-card tier-${card.borderTier} ${onClick ? 'selectable' : ''} ${selected ? 'selected' : ''}`}
      onClick={onClick}
      style={{
        opacity: card.hasAttackedThisTurn ? 0.78 : 1,
      }}
    >
      <div className="chem-card-header">
        <span className="chem-card-name" title={card.name}>
          {card.name}
        </span>
        <span className="chem-card-symbol">{card.symbol}</span>
      </div>
      <div className="chem-card-art">
        <img
          src={card.artworkPath || '/cards/HC22-M001.png'}
          alt={card.name}
          onError={(e) => {
            (e.currentTarget as HTMLImageElement).style.display = 'none';
          }}
        />
      </div>
      <div className="chem-card-stats" style={{ borderTop: `2px solid ${catColor}` }}>
        {card.category === 'Element' || card.category === 'Compound' ? (
          <>
            <span>ATK {card.effectiveAtk}</span>
            <span>DEF {card.effectiveDef}</span>
          </>
        ) : (
          <span style={{ color: catColor }}>{CATEGORY_LABELS[card.category]}</span>
        )}
      </div>
      {compactText && (
        <div className="chem-card-panel" style={{ fontSize: '0.6rem', padding: '3px 5px' }}>
          {compactText}
        </div>
      )}
    </div>
  );
}

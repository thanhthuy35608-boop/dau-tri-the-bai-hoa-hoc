import { ModalDialog } from './ModalDialog';
import { CATEGORY_COLORS, CATEGORY_LABELS } from './CardVisual';
import type { CardData } from '../types/game';

interface CardDetailModalProps {
  card: CardData | null;
  onClose: () => void;
}

export function CardDetailModal({ card, onClose }: CardDetailModalProps) {
  if (!card) return null;

  return (
    <ModalDialog open={!!card} title={`${card.name} (${card.symbol})`} onClose={onClose}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: 18 }}>
        <div className="lab-panel" style={{ padding: 12, textAlign: 'center' }}>
          {card.isStandard ? (
            <img
              src={card.artworkPath}
              alt={card.name}
              style={{ width: '100%', borderRadius: 8, border: '1px solid rgba(72,200,250,0.4)' }}
            />
          ) : (
            <div style={{ padding: '48px 16px', fontSize: '2.4rem', fontWeight: 900, color: '#48c8fa' }}>
              {card.symbol}
            </div>
          )}
          <div style={{ marginTop: 10, display: 'flex', justifyContent: 'space-between', fontSize: '0.85rem' }}>
            <span style={{ color: CATEGORY_COLORS[card.category], fontWeight: 800 }}>
              {CATEGORY_LABELS[card.category]}
            </span>
            <span>
              {card.isStandard ? `Bộ chuẩn: ${card.standardQuantity} lá` : 'Thẻ dự phòng / mở rộng'}
            </span>
          </div>
          {(card.category === 'Element' || card.category === 'Compound') && (
            <div style={{ marginTop: 8, fontWeight: 800, color: '#facc15' }}>
              ATK {card.atk} · DEF {card.def}
            </div>
          )}
          {card.formula && (
            <div style={{ marginTop: 8, fontSize: '0.84rem', color: '#93b4d8' }}>
              Công thức:{' '}
              {Object.entries(card.formula)
                .map(([el, qty]) => `${el}×${qty}`)
                .join(' + ')}
              {card.requiresHeating ? ' (+ Đun nóng t°)' : ''}
            </div>
          )}
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="lab-panel" style={{ padding: 12 }}>
            <div style={{ fontSize: '0.78rem', fontWeight: 800, color: '#48c8fa', marginBottom: 4 }}>
              QUY ƯỚC TRONG GAME (EXCEL V2.2)
            </div>
            <p style={{ margin: 0, lineHeight: 1.5, fontSize: '0.92rem' }}>{card.effectText}</p>
          </div>

          <div
            style={{
              background: '#f1f0e4',
              color: '#142638',
              borderRadius: 10,
              padding: 12,
              border: '1px solid #cbd5e1',
            }}
          >
            <div style={{ fontSize: '0.78rem', fontWeight: 800, color: '#496075', marginBottom: 4 }}>
              KIẾN THỨC HÓA HỌC THCS · {card.topic.toUpperCase()}
            </div>
            <p style={{ margin: 0, lineHeight: 1.5, fontSize: '0.92rem' }}>{card.chemistryKnowledge}</p>
          </div>

          {card.scientificNote && (
            <div
              style={{
                padding: 10,
                borderRadius: 8,
                background: 'rgba(234, 179, 8, 0.14)',
                border: '1px solid rgba(234, 179, 8, 0.5)',
                fontSize: '0.85rem',
                color: '#fde68a',
              }}
            >
              <strong>Lưu ý khoa học:</strong> {card.scientificNote}
            </div>
          )}

          <div style={{ fontSize: '0.8rem', color: '#93b4d8' }}>
            Mã thẻ: {card.figmaCopyCodes.join(', ')} · Mã gốc #{card.originalCode} · Cấp viền đồ họa {card.borderTier} (không cộng chỉ số)
          </div>
        </div>
      </div>
    </ModalDialog>
  );
}

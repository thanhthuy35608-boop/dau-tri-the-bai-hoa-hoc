import { useMemo, useState } from 'react';
import { CardCatalogTile } from '../components/CardVisual';
import { CardDetailModal } from '../components/CardDetailModal';
import type { CardCategory, CardData } from '../types/game';

interface DeckLibraryPageProps {
  catalog: CardData[];
  standardConfirmed: boolean;
  onConfirmStandardDeck: () => void;
}

export function DeckLibraryPage({ catalog, standardConfirmed, onConfirmStandardDeck }: DeckLibraryPageProps) {
  const [tab, setTab] = useState<'main' | 'extra' | 'backup'>('main');
  const [categoryFilter, setCategoryFilter] = useState<'ALL' | CardCategory>('ALL');
  const [searchText, setSearchText] = useState('');
  const [inspectCard, setInspectCard] = useState<CardData | null>(null);

  const items = useMemo(() => {
    const query = searchText.trim().toLowerCase();
    const list: Array<{ card: CardData; copyCode: string }> = [];

    for (const card of catalog) {
      if (tab === 'main' && (!card.isStandard || card.deckArea !== 'MainDeck')) continue;
      if (tab === 'extra' && (!card.isStandard || card.deckArea !== 'ExtraDeck')) continue;
      if (tab === 'backup' && card.isStandard) continue;
      if (categoryFilter !== 'ALL' && card.category !== categoryFilter) continue;

      if (query) {
        const hay = `${card.name} ${card.symbol} ${card.topic} ${card.effectText}`.toLowerCase();
        if (!hay.includes(query)) continue;
      }

      if (tab === 'backup') {
        list.push({ card, copyCode: `DỰ PHÒNG #${card.originalCode}` });
      } else {
        for (const code of card.figmaCopyCodes) {
          list.push({ card, copyCode: code });
        }
      }
    }
    return list;
  }, [catalog, tab, categoryFilter, searchText]);

  return (
    <div style={{ maxWidth: 1320, margin: '0 auto', padding: '18px 20px' }}>
      <div className="lab-panel" style={{ padding: 18, marginBottom: 18 }}>
        <div style={{ display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: 12 }}>
          <div>
            <div style={{ fontSize: '0.78rem', fontWeight: 800, color: '#48c8fa', letterSpacing: '0.08em' }}>
              HÓA HỌC CHIẾN THUẬT / CARD COLLECTION
            </div>
            <h1 style={{ margin: '4px 0', fontSize: '1.65rem', fontWeight: 900 }}>
              {tab === 'main' ? 'MAIN DECK · 40 LÁ' : tab === 'extra' ? 'EXTRA DECK · 20 LÁ' : 'THẺ DỰ PHÒNG / MỞ RỘNG'}
            </h1>
            <div style={{ fontSize: '0.88rem', color: '#93b4d8' }}>
              24 Nguyên tố · 5 Phép · 4 Bẫy · 3 Cân Bằng · 4 Thử Thách | Extra Deck: 20 Hợp chất (truy xuất theo công thức)
            </div>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 6 }}>
            <button
              type="button"
              className={`btn ${standardConfirmed ? 'btn-ghost' : 'btn-primary'}`}
              onClick={onConfirmStandardDeck}
            >
              {standardConfirmed ? '✓ Đang dùng Bộ bài chuẩn V2.2 (40/20)' : 'Xác nhận chọn Bộ bài chuẩn V2.2'}
            </button>
            <span style={{ fontSize: '0.76rem', color: '#93b4d8' }}>
              Cấp viền I·II·III chỉ phân biệt đồ họa — không cộng chỉ số.
            </span>
          </div>
        </div>

        <div style={{ display: 'flex', flexWrap: 'wrap', gap: 10, marginTop: 14, alignItems: 'center' }}>
          <button type="button" className={`btn ${tab === 'main' ? 'btn-primary' : 'btn-ghost'}`} onClick={() => setTab('main')}>
            Main Deck chuẩn (40)
          </button>
          <button type="button" className={`btn ${tab === 'extra' ? 'btn-purple' : 'btn-ghost'}`} onClick={() => setTab('extra')}>
            Extra Deck chuẩn (20)
          </button>
          <button type="button" className={`btn ${tab === 'backup' ? 'btn-amber' : 'btn-ghost'}`} onClick={() => setTab('backup')}>
            Thẻ dự phòng (13 loại)
          </button>

          <select
            aria-label="Lọc theo nhóm thẻ"
            value={categoryFilter}
            onChange={(e) => setCategoryFilter(e.target.value as 'ALL' | CardCategory)}
            style={{ padding: '9px 12px', borderRadius: 8, background: '#061226', color: '#fff', border: '1px solid rgba(72,200,250,0.4)' }}
          >
            <option value="ALL">Tất cả nhóm</option>
            <option value="Element">Nguyên tố / đơn chất</option>
            <option value="Compound">Hợp chất</option>
            <option value="Spell">Bài phép</option>
            <option value="Trap">Bài bẫy</option>
            <option value="Balance">Cân Bằng nguyên tử</option>
            <option value="Challenge">Thử Thách hóa học</option>
          </select>

          <input
            type="search"
            aria-label="Tìm thẻ bài theo tên hoặc ký hiệu"
            placeholder="Tìm tên, ký hiệu (H2O, Na, Mg...)"
            value={searchText}
            onChange={(e) => setSearchText(e.target.value)}
            style={{
              flex: '1 1 220px',
              padding: '9px 12px',
              borderRadius: 8,
              background: '#061226',
              color: '#fff',
              border: '1px solid rgba(72,200,250,0.4)',
            }}
          />
        </div>
      </div>

      {items.length === 0 ? (
        <div className="lab-panel" style={{ padding: 32, textAlign: 'center', color: '#93b4d8' }}>
          Không tìm thấy thẻ nào khớp bộ lọc hiện tại.
        </div>
      ) : (
        <div className="catalog-5-grid">
          {items.map(({ card, copyCode }) => (
            <CardCatalogTile
              key={`${card.id}-${copyCode}`}
              card={card}
              copyCode={copyCode}
              onSelect={() => setInspectCard(card)}
            />
          ))}
        </div>
      )}

      <CardDetailModal card={inspectCard} onClose={() => setInspectCard(null)} />
    </div>
  );
}

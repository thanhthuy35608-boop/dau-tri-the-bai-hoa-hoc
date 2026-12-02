import { useEffect, useMemo, useState } from 'react';
import { api } from '../services/apiClient';
import type { CardDefinitionDto, KnowledgeTopicDto, StandardDeckDto } from '../types/api';
import { ChemCardFull } from '../components/ChemCard';
import { CardDetailModal } from '../components/CardDetailModal';

type CatalogTab = 'standardMain' | 'standardExtra' | 'reserveMain' | 'extendedExtra' | 'knowledge';

export function DeckCatalogPage() {
  const [cards, setCards] = useState<CardDefinitionDto[]>([]);
  const [standardDeck, setStandardDeck] = useState<StandardDeckDto | null>(null);
  const [knowledge, setKnowledge] = useState<KnowledgeTopicDto[]>([]);
  const [tab, setTab] = useState<CatalogTab>('standardMain');
  const [search, setSearch] = useState('');
  const [selectedCard, setSelectedCard] = useState<CardDefinitionDto | null>(null);

  useEffect(() => {
    void Promise.all([api.getCards(), api.getStandardDeck(), api.getKnowledge()]).then(([c, d, k]) => {
      setCards(c);
      setStandardDeck(d);
      setKnowledge(k);
    });
  }, []);

  const qtyMap = useMemo(() => {
    const map = new Map<string, number>();
    if (standardDeck) {
      for (const e of standardDeck.mainDeckEntries) map.set(e.cardCode, e.quantity);
      for (const e of standardDeck.extraDeckEntries) map.set(e.cardCode, e.quantity);
    }
    return map;
  }, [standardDeck]);

  const tabCounts = useMemo(() => ({
    standardMain: cards.filter((c) => c.deckSection === 'MainDeck').length,
    standardExtra: cards.filter((c) => c.deckSection === 'ExtraDeck').length,
  }), [cards]);

  const filteredCards = useMemo(() => {
    const q = search.trim().toLowerCase();
    return cards.filter((c) => {
      if (tab === 'standardMain' && c.deckSection !== 'MainDeck') return false;
      if (tab === 'standardExtra' && c.deckSection !== 'ExtraDeck') return false;
      if (tab === 'reserveMain' && c.category !== 'Element') return false;
      if (tab === 'extendedExtra' && !['Spell', 'Trap', 'Balance', 'Challenge'].includes(c.category)) return false;
      if (!q) return true;
      return (
        c.name.toLowerCase().includes(q) ||
        c.formula.toLowerCase().includes(q) ||
        c.topic.toLowerCase().includes(q) ||
        c.cardCode.toLowerCase().includes(q)
      );
    });
  }, [cards, tab, search]);

  return (
    <div className="page-shell">
      <div className="lab-panel" style={{ marginBottom: 18 }}>
        <div className="lab-panel-header">
          <div>
            <h2 className="section-title">🃏 BỘ BÀI ĐẦY ĐỦ {cards.length || 93} LOẠI THẺ (41 MAIN + 66 EXTRA)</h2>
            <p className="muted-text">
              Mở khóa toàn bộ <strong>93 loại thẻ</strong> trong mỗi ván đấu: <strong>41 lá Main Deck</strong> (đủ 16
              Nguyên tố [28 lá], 5 Bài phép [6 lá], 4 Bài bẫy [4 lá], 3 Cân Bằng CB-∞) +{' '}
              <strong>1 lá Thử Thách Hóa Học cố định</strong> (dùng 5 lần/trận, mở 1/52 câu hỏi) +{' '}
              <strong>66 lá Extra Deck</strong> (đủ 66 Hợp chất).
            </p>
          </div>
          {tab !== 'knowledge' && (
            <input
              className="form-input"
              style={{ width: 260 }}
              placeholder="Tìm tên, công thức (H₂O, Fe, Na)..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
          )}
        </div>

        <div className="tabs-row" style={{ marginBottom: 0 }}>
          <button className={`tab-btn ${tab === 'standardMain' ? 'active' : ''}`} onClick={() => setTab('standardMain')}>
            Main Deck (41 lá + 1 Thử Thách / {tabCounts.standardMain || 27} loại)
          </button>
          <button className={`tab-btn ${tab === 'standardExtra' ? 'active' : ''}`} onClick={() => setTab('standardExtra')}>
            Extra Deck (66 lá / {tabCounts.standardExtra || 66} loại Hợp chất)
          </button>
          <button className={`tab-btn ${tab === 'reserveMain' ? 'active' : ''}`} onClick={() => setTab('reserveMain')}>
            Nguyên tố / Đơn chất (16 loại)
          </button>
          <button className={`tab-btn ${tab === 'extendedExtra' ? 'active' : ''}`} onClick={() => setTab('extendedExtra')}>
            Phép · Bẫy · Cân Bằng · Thử Thách (11 loại)
          </button>
          <button className={`tab-btn ${tab === 'knowledge' ? 'active' : ''}`} onClick={() => setTab('knowledge')}>
            📘 Tra cứu kiến thức THCS ({knowledge.length})
          </button>
        </div>
      </div>

      {tab === 'knowledge' ? (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="safety-banner">
            ⚠ Các phản ứng nguy hiểm (Na + H₂O, Cl₂, axit đặc...) chỉ học qua mô phỏng thẻ bài — tuyệt đối không tự thực hiện thí nghiệm.
          </div>
          {knowledge.map((k) => (
            <div key={k.id} className="lab-panel" style={{ padding: 16 }}>
              <div style={{ fontWeight: 800, fontSize: 16, color: 'var(--cat-element)', marginBottom: 6 }}>
                {k.topic}
              </div>
              <p style={{ margin: '0 0 8px', fontSize: 14, lineHeight: 1.55 }}>
                <strong>Kiến thức cốt lõi THCS:</strong> {k.coreKnowledgeVi}
              </p>
              <p className="muted-text" style={{ fontSize: 13 }}>
                <strong>Cách đưa vào trò chơi:</strong> {k.gameApplicationVi}
              </p>
            </div>
          ))}
        </div>
      ) : filteredCards.length === 0 ? (
        <div className="lab-panel" style={{ textAlign: 'center', padding: 40 }}>
          <p className="muted-text">Không tìm thấy lá bài phù hợp với từ khóa "{search}".</p>
        </div>
      ) : (
        <div className="catalog-grid">
          {filteredCards.map((card) => (
            <ChemCardFull
              key={card.cardCode}
              card={card}
              quantityBadge={qtyMap.get(card.cardCode)}
              onClick={() => setSelectedCard(card)}
            />
          ))}
        </div>
      )}

      <CardDetailModal card={selectedCard} onClose={() => setSelectedCard(null)} />
    </div>
  );
}

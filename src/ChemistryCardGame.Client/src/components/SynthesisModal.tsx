import { useMemo, useState } from 'react';
import type { BattlePosition, CardInstanceViewDto, MatchSnapshotDto, SynthesisCandidateDto } from '../types/api';

export function SynthesisModal({
  snapshot,
  busy,
  onConfirm,
  onClose,
}: {
  snapshot: MatchSnapshotDto;
  busy: boolean;
  onConfirm: (payload: {
    recipeCardCode: string;
    materialInstanceIds: string[];
    balanceCardInstanceId?: string;
    preferredPosition: BattlePosition;
  }) => Promise<void>;
  onClose: () => void;
}) {
  const elementPool = useMemo(() => {
    const fieldEls = snapshot.viewer.monsterSlots
      .filter((s) => s.card && s.card.category === 'Element')
      .map((s) => ({ card: s.card!, sourceLabel: `Ô sân ${s.slotIndex + 1}` }));
    const handEls = snapshot.viewer.hand
      .filter((c) => c.category === 'Element')
      .map((c) => ({ card: c, sourceLabel: 'Trên tay' }));
    return [...fieldEls, ...handEls];
  }, [snapshot.viewer]);

  const ownedSymbols = useMemo(
    () => new Set(elementPool.map((x) => x.card.formula.toLowerCase())),
    [elementPool]
  );

  // Yêu cầu: Chỉ hiển thị các hợp chất có thể tạo từ các lá nguyên tố đơn chất hiện đang có (trên tay / trên sân)
  const craftableSyntheses = useMemo(
    () =>
      snapshot.availableSyntheses.filter((r) =>
        r.requiredElements.every((el) => ownedSymbols.has(el.toLowerCase()))
      ),
    [snapshot.availableSyntheses, ownedSymbols]
  );

  const [selectedRecipe, setSelectedRecipe] = useState<SynthesisCandidateDto | null>(
    () => craftableSyntheses.find((s) => s.canSynthesizeNow) || craftableSyntheses[0] || null
  );
  const [selectedMaterials, setSelectedMaterials] = useState<Record<string, string>>({});
  const [selectedBalanceId, setSelectedBalanceId] = useState<string>(
    snapshot.viewer.hand.find((c) => c.category === 'Balance')?.instanceId || ''
  );
  const [position, setPosition] = useState<BattlePosition>('Attack');
  const [localError, setLocalError] = useState<string | null>(null);

  const balanceCards = useMemo(
    () => snapshot.viewer.hand.filter((c) => c.category === 'Balance'),
    [snapshot.viewer.hand]
  );

  const handleChooseRecipe = (recipe: SynthesisCandidateDto) => {
    setSelectedRecipe(recipe);
    setLocalError(null);
    // Tự động chọn sẵn 1 nguyên liệu gợi ý cho mỗi nguyên tố bắt buộc (người chơi có thể đổi)
    const autoMap: Record<string, string> = {};
    const usedIds = new Set<string>();
    const fieldFull = snapshot.viewer.monsterSlots.every((s) => s.card !== null && s.card !== undefined);
    let pickedField = false;

    for (const el of recipe.requiredElements) {
      let pick = fieldFull && !pickedField
        ? elementPool.find((x) => x.sourceLabel.startsWith('Ô sân') && x.card.formula.toLowerCase() === el.toLowerCase() && !usedIds.has(x.card.instanceId))
        : undefined;
      if (pick) pickedField = true;
      pick =
        pick ||
        elementPool.find((x) => x.card.formula.toLowerCase() === el.toLowerCase() && !usedIds.has(x.card.instanceId));
      if (pick) {
        autoMap[el] = pick.card.instanceId;
        usedIds.add(pick.card.instanceId);
      }
    }
    setSelectedMaterials(autoMap);
    if (recipe.requiresBalanceCard && !selectedBalanceId && balanceCards[0]) {
      setSelectedBalanceId(balanceCards[0].instanceId);
    }
  };

  // Auto-init once if empty
  const effectiveMap = useMemo(() => {
    if (!selectedRecipe) return {};
    const map = { ...selectedMaterials };
    const usedIds = new Set(Object.values(map));
    for (const el of selectedRecipe.requiredElements) {
      if (!map[el]) {
        const pick = elementPool.find((x) => x.card.formula.toLowerCase() === el.toLowerCase() && !usedIds.has(x.card.instanceId));
        if (pick) {
          map[el] = pick.card.instanceId;
          usedIds.add(pick.card.instanceId);
        }
      }
    }
    return map;
  }, [selectedRecipe, selectedMaterials, elementPool]);

  const handleSubmit = async () => {
    if (!selectedRecipe) return;
    setLocalError(null);
    const matIds = selectedRecipe.requiredElements.map((el) => effectiveMap[el]).filter(Boolean);
    if (matIds.length !== selectedRecipe.requiredElements.length) {
      setLocalError('Vui lòng chọn đủ 1 lá Nguyên tố cho từng nguyên tố trong công thức.');
      return;
    }
    if (selectedRecipe.requiresBalanceCard && !selectedBalanceId) {
      setLocalError('Hợp chất phức tạp bắt buộc chọn thêm 1 lá Cân Bằng nguyên tử (CB-∞).');
      return;
    }

    try {
      await onConfirm({
        recipeCardCode: selectedRecipe.recipeCardCode,
        materialInstanceIds: matIds,
        balanceCardInstanceId: selectedRecipe.requiresBalanceCard ? selectedBalanceId : undefined,
        preferredPosition: position,
      });
    } catch (err) {
      setLocalError(err instanceof Error ? err.message : 'Không thể tổng hợp.');
    }
  };

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div className="modal-box" style={{ maxWidth: 920, borderColor: 'var(--cat-compound)' }} onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <div>
            <h3 className="section-title" style={{ color: 'var(--cat-compound)' }}>
              ⚗️ TỔNG HỢP HỢP CHẤT (EXTRA DECK · {snapshot.viewer.extraDeckCount} LÁ)
            </h3>
            <p className="muted-text">
              Thanh toán nguyên tử: chỉ trừ nguyên liệu khi bạn bấm Xác nhận. Hủy hoặc hết giờ sẽ hoàn nguyên 100%.
            </p>
          </div>
          <button className="btn btn-ghost btn-sm" onClick={onClose}>
            ✕ Hủy (Hoàn nguyên)
          </button>
        </div>

        {localError && <div className="error-banner">{localError}</div>}

        <div className="two-col-grid">
          {/* Bước 1: Chọn công thức Extra Deck */}
          <div>
            <div className="form-label" style={{ marginBottom: 8 }}>
              Bước 1 · Hợp chất tạo được từ Nguyên tố hiện có ({craftableSyntheses.length} / {snapshot.viewer.extraDeckCount} Extra)
            </div>
            <div style={{ fontSize: 11.5, color: '#9ee7ff', marginBottom: 8 }}>
              Nguyên tố đang có:{' '}
              <strong>
                {elementPool.length > 0
                  ? Array.from(new Set(elementPool.map((x) => x.card.formula))).join(', ')
                  : 'Chưa có lá nguyên tố nào'}
              </strong>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 8, maxHeight: 380, overflowY: 'auto', paddingRight: 4 }}>
              {craftableSyntheses.length === 0 ? (
                <div className="lab-panel" style={{ padding: 16, textAlign: 'center' }}>
                  <p className="muted-text" style={{ lineHeight: 1.55 }}>
                    Chưa có hợp chất nào tạo được từ các lá Nguyên tố hiện có trên tay/sân của bạn. Hãy rút thêm hoặc
                    ghép thêm Nguyên tố khác!
                  </p>
                </div>
              ) : (
                craftableSyntheses.map((r) => {
                  const active = selectedRecipe?.recipeCardCode === r.recipeCardCode;
                  return (
                    <button
                      key={r.recipeCardCode}
                      type="button"
                      className="mode-card"
                      style={{
                        padding: '10px 12px',
                        borderColor: active
                          ? 'var(--cat-compound)'
                          : r.canSynthesizeNow
                          ? 'rgba(107, 241, 166, 0.55)'
                          : 'rgba(255, 214, 102, 0.45)',
                        opacity: r.canSynthesizeNow ? 1 : 0.8,
                      }}
                      onClick={() => handleChooseRecipe(r)}
                    >
                      <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                        <img
                          src={r.artworkPath}
                          alt={r.name}
                          style={{ width: 42, height: 42, borderRadius: 6, objectFit: 'cover', border: '1px solid var(--cat-compound)' }}
                        />
                        <div>
                          <div style={{ fontWeight: 800, fontSize: 13 }}>
                            {r.name} <span style={{ color: 'var(--cat-compound)' }}>({r.formula})</span>
                          </div>
                          <div style={{ fontSize: 11, color: 'var(--card-meta-muted)' }}>
                            ATK {r.baseAtk} · DEF {r.baseDef} · Cần [{r.requiredElements.join(' + ')}] ·{' '}
                            {r.isComplex ? 'Phức tạp (+CB-∞)' : 'Đơn giản'}
                          </div>
                          {!r.canSynthesizeNow && r.unavailableReason && (
                            <div style={{ fontSize: 11, color: '#ffd166', marginTop: 2 }}>{r.unavailableReason}</div>
                          )}
                        </div>
                      </div>
                      <span
                        style={{
                          fontSize: 11,
                          fontWeight: 800,
                          color: r.canSynthesizeNow ? 'var(--cat-spell)' : '#ffd166',
                        }}
                      >
                        {r.canSynthesizeNow ? 'SẴN SÀNG' : 'THIẾU ĐIỀU KIỆN'}
                      </span>
                    </button>
                  );
                })
              )}
            </div>
          </div>

          {/* Bước 2–4: Chọn nguyên liệu, CB-∞ & Xác nhận */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            {selectedRecipe ? (
              <>
                <div className="lab-panel" style={{ padding: 14 }}>
                  <div className="form-label" style={{ marginBottom: 8, color: 'var(--cat-element)' }}>
                    Bước 2 · Chọn 1 Nguyên tố cho mỗi thành phần ({selectedRecipe.formula})
                  </div>
                  {selectedRecipe.requiredElements.map((el) => {
                    const options = elementPool.filter((x) => x.card.formula.toLowerCase() === el.toLowerCase());
                    return (
                      <div key={el} className="form-group" style={{ marginBottom: 10 }}>
                        <label className="form-label">Nguyên tố {el}</label>
                        {options.length > 0 ? (
                          <select
                            className="form-input"
                            value={effectiveMap[el] || ''}
                            onChange={(e) => setSelectedMaterials({ ...effectiveMap, [el]: e.target.value })}
                          >
                            {options.map(({ card, sourceLabel }) => (
                              <option key={card.instanceId} value={card.instanceId}>
                                {card.name} ({card.formula}) — {sourceLabel} (ATK {card.effectiveAtk}/DEF {card.effectiveDef})
                              </option>
                            ))}
                          </select>
                        ) : (
                          <div className="error-banner" style={{ marginBottom: 0, padding: '6px 10px' }}>
                            Thiếu hoàn toàn lá Nguyên tố {el} trên tay/sân!
                          </div>
                        )}
                      </div>
                    );
                  })}

                  {selectedRecipe.requiresBalanceCard && (
                    <div className="form-group" style={{ marginBottom: 0 }}>
                      <label className="form-label" style={{ color: 'var(--cat-balance)' }}>
                        Bước 3 · Lá Cân Bằng nguyên tử (CB-∞) — Bắt buộc
                      </label>
                      {balanceCards.length > 0 ? (
                        <select
                          className="form-input"
                          value={selectedBalanceId}
                          onChange={(e) => setSelectedBalanceId(e.target.value)}
                        >
                          {balanceCards.map((b: CardInstanceViewDto, idx: number) => (
                            <option key={b.instanceId} value={b.instanceId}>
                              Cân Bằng nguyên tử (CB-∞) · Bản #{idx + 1} (Trên tay)
                            </option>
                          ))}
                        </select>
                      ) : (
                        <div className="error-banner" style={{ marginBottom: 0, padding: '6px 10px' }}>
                          Không có lá Cân Bằng nguyên tử (CB-∞) trên tay!
                        </div>
                      )}
                    </div>
                  )}
                </div>

                <div className="lab-panel" style={{ padding: 14, borderColor: 'rgba(188, 146, 255, 0.5)' }}>
                  <div className="form-label" style={{ marginBottom: 8 }}>
                    Bước 4 · Chọn thế triệu hồi & Chi phí hiến tế
                  </div>
                  <div style={{ display: 'flex', gap: 10, marginBottom: 10 }}>
                    <button
                      type="button"
                      className={`btn btn-sm ${position === 'Attack' ? 'btn-danger' : 'btn-ghost'}`}
                      onClick={() => setPosition('Attack')}
                    >
                      ⚔ Thế Công (ATK {selectedRecipe.baseAtk})
                    </button>
                    <button
                      type="button"
                      className={`btn btn-sm ${position === 'Defense' ? 'btn-primary' : 'btn-ghost'}`}
                      onClick={() => setPosition('Defense')}
                    >
                      🛡 Thế Thủ (DEF {selectedRecipe.baseDef})
                    </button>
                  </div>
                  <p className="muted-text" style={{ marginBottom: 8 }}>
                    Hiến tế: <strong>{selectedRecipe.requiredElements.join(' + ')}</strong>
                    {selectedRecipe.requiresBalanceCard ? ' + 1 lá CB-∞' : ''} → Triệu hồi{' '}
                    <strong style={{ color: 'var(--cat-compound)' }}>
                      {selectedRecipe.name} ({selectedRecipe.formula})
                    </strong>
                    .
                  </p>
                  <div className="safety-banner">
                    Lưu ý khoa học: Cơ chế Cân Bằng CB-∞ là quy ước gameplay bù chỉ số nguyên tử, không thay thế nguyên tố vắng mặt.
                  </div>
                </div>

                <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 10 }}>
                  <button type="button" className="btn btn-ghost" onClick={onClose}>
                    Hủy (Không mất bài)
                  </button>
                  <button
                    type="button"
                    className="btn btn-purple"
                    disabled={busy || !selectedRecipe.canSynthesizeNow}
                    onClick={() => void handleSubmit()}
                  >
                    {busy ? 'Đang xử lý...' : `⚗️ Xác nhận Tổng hợp ${selectedRecipe.formula}`}
                  </button>
                </div>
              </>
            ) : (
              <p className="muted-text">Không còn công thức nào trong Extra Deck.</p>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}

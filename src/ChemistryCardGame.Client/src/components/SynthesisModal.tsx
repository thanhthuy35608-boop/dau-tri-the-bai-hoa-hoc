import { useMemo, useState } from 'react';
import { ModalDialog } from './ModalDialog';
import type { CardData, CardInstanceView, MatchView } from '../types/game';

interface SynthesisModalProps {
  open: boolean;
  match: MatchView;
  catalog: CardData[];
  submitting: boolean;
  onClose: () => void;
  onConfirm: (compoundCardId: string, ingredientIds: string[], balanceId?: string, targetCardId?: string) => void;
}

export function SynthesisModal({ open, match, catalog, submitting, onClose, onConfirm }: SynthesisModalProps) {
  const compounds = useMemo(
    () =>
      catalog.filter(
        (c) => c.category === 'Compound' && c.isStandard && (match.self.extraDeckRemaining[c.id] ?? 0) > 0,
      ),
    [catalog, match.self.extraDeckRemaining],
  );

  const [selectedCompoundId, setSelectedCompoundId] = useState<string>(compounds[0]?.id ?? 'CARD-026');
  const [selectedIngredients, setSelectedIngredients] = useState<Record<string, string>>({});
  const [selectedBalanceId, setSelectedBalanceId] = useState<string>('');
  const [selectedEffectTargetId, setSelectedEffectTargetId] = useState<string>('');

  const activeCompound = compounds.find((c) => c.id === selectedCompoundId) ?? compounds[0];
  const formula = activeCompound?.formula ?? {};
  const isComplex =
    Object.keys(formula).length >= 3 || Object.values(formula).some((count) => count >= 3);

  const availableElements: Array<{ inst: CardInstanceView; sourceLabel: string }> = [
    ...match.self.hand.filter((c) => c.category === 'Element').map((inst) => ({ inst, sourceLabel: 'Trên tay' })),
    ...match.self.monsterSlots
      .filter((c): c is CardInstanceView => c !== null && c.category === 'Element')
      .map((inst) => ({ inst, sourceLabel: 'Trên sân' })),
  ];

  const balanceCards = match.self.hand.filter((c) => c.category === 'Balance');

  const missingElements = Object.keys(formula).filter((sym) => !selectedIngredients[sym]);
  const heatingMissing = Boolean(activeCompound?.requiresHeating && !match.self.heatingUnlockedThisTurn);
  const balanceMissing = isComplex && !selectedBalanceId;
  const hasFreeSlotOrFieldIngredient =
    match.self.monsterSlots.some((s) => s === null) ||
    Object.values(selectedIngredients).some((id) => match.self.monsterSlots.some((s) => s?.instanceId === id));

  const canConfirm =
    Boolean(activeCompound) &&
    missingElements.length === 0 &&
    !heatingMissing &&
    !balanceMissing &&
    hasFreeSlotOrFieldIngredient &&
    !submitting;

  return (
    <ModalDialog open={open} title="TỔNG HỢP HỢP CHẤT (EXTRA DECK)" onClose={onClose}>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
        <div>
          <div style={{ fontSize: '0.86rem', color: '#93b4d8', marginBottom: 6 }}>
            1. Chọn công thức Hợp chất có sẵn trong Extra Deck ({match.self.extraDeckTotalCount} lá):
          </div>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8 }}>
            {compounds.map((c) => {
              const rem = match.self.extraDeckRemaining[c.id] ?? 0;
              const active = c.id === activeCompound?.id;
              return (
                <button
                  key={c.id}
                  type="button"
                  className={`btn ${active ? 'btn-purple' : 'btn-ghost'}`}
                  style={{ padding: '7px 11px', fontSize: '0.84rem' }}
                  onClick={() => {
                    setSelectedCompoundId(c.id);
                    setSelectedIngredients({});
                    setSelectedBalanceId('');
                  }}
                >
                  {c.symbol} · {c.name} ({rem})
                </button>
              );
            })}
          </div>
        </div>

        {activeCompound && (
          <div className="lab-panel" style={{ padding: 12 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: 8 }}>
              <strong>
                {activeCompound.name} ({activeCompound.symbol}) — ATK {activeCompound.atk} / DEF {activeCompound.def}
              </strong>
              <span style={{ color: isComplex ? '#facc15' : '#48c8fa', fontWeight: 700 }}>
                {isComplex ? 'Hợp chất PHỨC TẠP (Cần 1 lá Cân Bằng)' : 'Hợp chất ĐƠN GIẢN (Không cần Cân Bằng)'}
              </span>
            </div>
            <div style={{ fontSize: '0.85rem', color: '#cbd5e1', marginTop: 6 }}>{activeCompound.effectText}</div>
            {heatingMissing && (
              <div className="error-banner" style={{ marginTop: 8, marginBottom: 0 }}>
                Yêu cầu kích hoạt lá Phép <strong>Đun nóng (t°)</strong> trong lượt này trước khi tổng hợp MgO!
              </div>
            )}
          </div>
        )}

        <div>
          <div style={{ fontSize: '0.86rem', color: '#93b4d8', marginBottom: 6 }}>
            2. Chọn đúng 1 lá đại diện cho từng nguyên tố trong công thức (từ Tay bài hoặc Sân đấu):
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(170px, 1fr))', gap: 10 }}>
            {Object.keys(formula).map((sym) => {
              const matching = availableElements.filter(
                (item) => item.inst.symbol.toLowerCase() === sym.toLowerCase(),
              );
              return (
                <div key={sym} className="lab-panel" style={{ padding: 10 }}>
                  <div style={{ fontWeight: 800, color: '#48c8fa', marginBottom: 6 }}>
                    Nguyên tố {sym} (cần 1 lá)
                  </div>
                  {matching.length === 0 ? (
                    <div style={{ fontSize: '0.82rem', color: '#f87171' }}>Không có lá {sym} trên tay/sân</div>
                  ) : (
                    matching.map(({ inst, sourceLabel }) => {
                      const picked = selectedIngredients[sym] === inst.instanceId;
                      return (
                        <button
                          key={inst.instanceId}
                          type="button"
                          className={`btn ${picked ? 'btn-primary' : 'btn-ghost'}`}
                          style={{ width: '100%', marginBottom: 6, padding: '6px 8px', fontSize: '0.82rem' }}
                          onClick={() => setSelectedIngredients((prev) => ({ ...prev, [sym]: inst.instanceId }))}
                        >
                          {inst.name} ({sourceLabel})
                        </button>
                      );
                    })
                  )}
                </div>
              );
            })}
          </div>
        </div>

        {isComplex && (
          <div>
            <div style={{ fontSize: '0.86rem', color: '#facc15', marginBottom: 6 }}>
              3. Chọn đúng 1 lá Cân Bằng nguyên tử (CB-∞) trên tay:
            </div>
            {balanceCards.length === 0 ? (
              <div className="error-banner">Bạn không có lá Cân Bằng nguyên tử trên tay.</div>
            ) : (
              <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
                {balanceCards.map((b, i) => (
                  <button
                    key={b.instanceId}
                    type="button"
                    className={`btn ${selectedBalanceId === b.instanceId ? 'btn-primary' : 'btn-ghost'}`}
                    onClick={() => setSelectedBalanceId(b.instanceId)}
                  >
                    Cân Bằng nguyên tử #{i + 1}
                  </button>
                ))}
              </div>
            )}
          </div>
        )}

        {activeCompound?.id === 'CARD-026' && match.self.monsterSlots.some((m) => m !== null) && (
          <div>
            <div style={{ fontSize: '0.84rem', color: '#93b4d8', marginBottom: 4 }}>
              Tùy chọn mục tiêu bảo vệ khỏi Đun nóng cho Nước (H₂O) (mặc định bảo vệ chính H₂O):
            </div>
            <select
              value={selectedEffectTargetId}
              onChange={(e) => setSelectedEffectTargetId(e.target.value)}
              style={{ padding: 8, borderRadius: 6, background: '#061226', color: '#fff', border: '1px solid #48c8fa' }}
            >
              <option value="">Bảo vệ chính H₂O vừa tổng hợp</option>
              {match.self.monsterSlots
                .filter((m): m is CardInstanceView => m !== null)
                .map((m) => (
                  <option key={m.instanceId} value={m.instanceId}>
                    {m.name} ({m.symbol})
                  </option>
                ))}
            </select>
          </div>
        )}

        <div className="lab-panel" style={{ padding: 10, fontSize: '0.85rem', color: '#cbd5e1' }}>
          <strong>Tổng chi phí hiến tế:</strong>{' '}
          {Object.keys(formula).length} lá Nguyên tố ({Object.keys(formula).join(', ')})
          {isComplex ? ' + 1 lá Cân Bằng nguyên tử' : ' (không dùng Cân Bằng)'}.{' '}
          <em>Hủy thao tác trước khi xác nhận sẽ không mất lá nào.</em>
        </div>

        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 10 }}>
          <button type="button" className="btn btn-ghost" onClick={onClose}>
            Hủy (Giữ nguyên bài)
          </button>
          <button
            type="button"
            className="btn btn-purple"
            disabled={!canConfirm}
            onClick={() =>
              activeCompound &&
              onConfirm(
                activeCompound.id,
                Object.values(selectedIngredients),
                isComplex ? selectedBalanceId : undefined,
                selectedEffectTargetId || undefined,
              )
            }
          >
            {submitting ? 'Đang xử lý...' : 'Xác nhận Tổng hợp'}
          </button>
        </div>
      </div>
    </ModalDialog>
  );
}

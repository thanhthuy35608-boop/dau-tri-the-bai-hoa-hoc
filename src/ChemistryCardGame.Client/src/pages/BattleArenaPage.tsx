import { useEffect, useMemo, useState } from 'react';
import { CompactBattleCard } from '../components/CardVisual';
import { CardDetailModal } from '../components/CardDetailModal';
import { ChallengeModal } from '../components/ChallengeModal';
import { ModalDialog } from '../components/ModalDialog';
import { SynthesisModal } from '../components/SynthesisModal';
import { api } from '../services/apiClient';
import { audioManager, type SfxEvent } from '../services/audioManager';
import type { ActionRequest, CardData, CardInstanceView, CardPosition, MatchView } from '../types/game';

interface BattleArenaPageProps {
  initialMatch: MatchView;
  catalog: CardData[];
  onMatchReplaced: (nextMatch: MatchView) => void;
  onExitToMenu: () => void;
}

function formatClock(seconds: number): string {
  const s = Math.max(0, Math.floor(seconds));
  const m = Math.floor(s / 60);
  const rem = s % 60;
  return `${String(m).padStart(2, '0')}:${String(rem).padStart(2, '0')}`;
}

export function BattleArenaPage({ initialMatch, catalog, onMatchReplaced, onExitToMenu }: BattleArenaPageProps) {
  const [match, setMatch] = useState<MatchView>(initialMatch);
  const [selectedHandId, setSelectedHandId] = useState<string | null>(null);
  const [selectedBoardId, setSelectedBoardId] = useState<string | null>(null);
  const [placePosition, setPlacePosition] = useState<CardPosition>('Attack');
  const [targetingMode, setTargetingMode] = useState<'none' | 'attack' | 'spell' | 'boardEffect'>('none');
  const [pendingActionCard, setPendingActionCard] = useState<CardInstanceView | null>(null);
  const [synthOpen, setSynthOpen] = useState(false);
  const [pauseOpen, setPauseOpen] = useState(false);
  const [inspectData, setInspectData] = useState<CardData | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [feedback, setFeedback] = useState<string | null>(null);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  const [saveNotice, setSaveNotice] = useState<string | null>(null);
  const [nowMs, setNowMs] = useState(Date.now());

  useEffect(() => {
    setMatch((prev) => {
      if (initialMatch.matchId !== prev.matchId || initialMatch.version >= prev.version) {
        return initialMatch;
      }
      return prev;
    });
  }, [initialMatch]);

  // 1s local UI ticker + fallback server sync every 2s
  useEffect(() => {
    const tickId = window.setInterval(() => setNowMs(Date.now()), 500);
    const syncId = window.setInterval(async () => {
      if (match.status !== 'Playing') return;
      try {
        const fresh = await api.getMatchView(match.matchId);
        setMatch((prev) => (fresh.version > prev.version || fresh.status !== prev.status ? fresh : prev));
      } catch {
        // ignore transient poll
      }
    }, 2000);
    return () => {
      window.clearInterval(tickId);
      window.clearInterval(syncId);
    };
  }, [match.matchId, match.status]);

  const isMyTurn = match.status === 'Playing' && match.activePlayerId === match.self.playerId;
  const turnSecondsLeft = Math.max(0, Math.ceil((new Date(match.turnDeadlineUtc).getTime() - nowMs) / 1000));
  const matchSecondsLeft = Math.max(0, Math.ceil((new Date(match.matchDeadlineUtc).getTime() - nowMs) / 1000));

  const selectedHandCard = useMemo(
    () => match.self.hand.find((c) => c.instanceId === selectedHandId) ?? null,
    [match.self.hand, selectedHandId],
  );
  const selectedBoardCard = useMemo(
    () => match.self.monsterSlots.find((c) => c?.instanceId === selectedBoardId) ?? null,
    [match.self.monsterSlots, selectedBoardId],
  );

  const sendAction = async (partial: Omit<ActionRequest, 'actionId' | 'matchId'>, sfx?: SfxEvent) => {
    setErrorMsg(null);
    setSubmitting(true);
    try {
      const res = await api.executeAction(match.matchId, {
        actionId: crypto.randomUUID(),
        matchId: match.matchId,
        ...partial,
      });
      if (!res.succeeded) {
        setErrorMsg(res.message);
        return;
      }
      if (res.updatedView) {
        setMatch(res.updatedView);
      }
      setFeedback(res.message);
      setTargetingMode('none');
      setPendingActionCard(null);
      setSelectedHandId(null);
      if (sfx) audioManager.playSfx(sfx);
    } catch (ex) {
      setErrorMsg(ex instanceof Error ? ex.message : 'Thao tác không hợp lệ.');
    } finally {
      setSubmitting(false);
    }
  };

  const handlePlaceOrUseHandCard = async () => {
    if (!selectedHandCard) {
      setErrorMsg('Hãy chọn 1 lá bài trên tay trước khi bấm ĐẶT BÀI.');
      return;
    }

    if (selectedHandCard.category === 'Element') {
      await sendAction(
        {
          actionType: 'PlaceElement',
          primaryCardInstanceId: selectedHandCard.instanceId,
          desiredPosition: placePosition,
        },
        'place',
      );
      return;
    }

    if (selectedHandCard.category === 'Trap') {
      await sendAction(
        {
          actionType: 'SetTrap',
          primaryCardInstanceId: selectedHandCard.instanceId,
        },
        'place',
      );
      return;
    }

    if (selectedHandCard.category === 'Challenge') {
      await sendAction(
        {
          actionType: 'ActivateChallenge',
          primaryCardInstanceId: selectedHandCard.instanceId,
        },
        'click',
      );
      return;
    }

    if (selectedHandCard.category === 'Balance') {
      setSynthOpen(true);
      return;
    }

    // Spell card
    if (selectedHandCard.originalCode === 18 || selectedHandCard.originalCode === 19) {
      setPendingActionCard(selectedHandCard);
      setTargetingMode('spell');
      setFeedback(
        selectedHandCard.originalCode === 18
          ? 'Chọn 1 lá kim loại Mg/Al/Zn/Fe trên sân đối thủ để dùng Axit loãng.'
          : 'Chọn 1 Hợp chất trên sân của bạn để Điện phân.',
      );
      return;
    }

    await sendAction(
      {
        actionType: 'ActivateSpell',
        primaryCardInstanceId: selectedHandCard.instanceId,
      },
      'place',
    );
  };

  const handleAttackButton = async () => {
    if (!isMyTurn) return;
    if (match.currentPhase === 'Action') {
      await sendAction({ actionType: 'AdvanceToBattle' }, 'click');
      return;
    }

    if (!selectedBoardCard) {
      setErrorMsg('Hãy chọn 1 lá đang ở thế Công trên sân của bạn để tấn công.');
      return;
    }

    const oppMonsters = match.opponent.monsterSlots.filter((m): m is CardInstanceView => m !== null);
    if (oppMonsters.length === 0) {
      await sendAction(
        {
          actionType: 'Attack',
          primaryCardInstanceId: selectedBoardCard.instanceId,
        },
        'attack',
      );
      return;
    }

    setPendingActionCard(selectedBoardCard);
    setTargetingMode('attack');
    setFeedback(`Chọn mục tiêu trên sân đối thủ để ${selectedBoardCard.name} tấn công.`);
  };

  const handleOpponentMonsterClick = async (target: CardInstanceView) => {
    if (targetingMode === 'attack' && pendingActionCard) {
      await sendAction(
        {
          actionType: 'Attack',
          primaryCardInstanceId: pendingActionCard.instanceId,
          targetCardInstanceId: target.instanceId,
        },
        'attack',
      );
    } else if (targetingMode === 'spell' && pendingActionCard?.originalCode === 18) {
      await sendAction(
        {
          actionType: 'ActivateSpell',
          primaryCardInstanceId: pendingActionCard.instanceId,
          targetCardInstanceId: target.instanceId,
        },
        'place',
      );
    } else {
      const def = catalog.find((c) => c.id === target.cardId);
      if (def) setInspectData(def);
    }
  };

  const handleOwnMonsterClick = async (card: CardInstanceView) => {
    if (targetingMode === 'spell' && pendingActionCard?.originalCode === 19) {
      await sendAction(
        {
          actionType: 'ActivateSpell',
          primaryCardInstanceId: pendingActionCard.instanceId,
          targetCardInstanceId: card.instanceId,
        },
        'synthesize',
      );
      return;
    }

    if (targetingMode === 'boardEffect' && pendingActionCard) {
      await sendAction(
        {
          actionType: 'ActivateBoardEffect',
          primaryCardInstanceId: pendingActionCard.instanceId,
          targetCardInstanceId: card.instanceId,
        },
        'place',
      );
      return;
    }

    setSelectedBoardId((prev) => (prev === card.instanceId ? null : card.instanceId));
  };

  const handleSaveMatch = async () => {
    try {
      await api.saveSnapshot(match.matchId);
      const saveKey = `match_${match.matchId.replace(/-/g, '')}`;
      setSaveNotice(`Đã lưu ván! Mã khôi phục: ${saveKey}`);
    } catch (ex) {
      setErrorMsg(ex instanceof Error ? ex.message : 'Không thể lưu ván đấu.');
    }
  };

  const oppLpPct = Math.round((match.opponent.lifePoints / match.opponent.maxLifePoints) * 100);
  const selfLpPct = Math.round((match.self.lifePoints / match.self.maxLifePoints) * 100);

  return (
    <div className="arena-shell">
      {/* HUD Top Row matching Figma 4:2 */}
      <div className="arena-hud-top">
        <div className="player-hud-box">
          <img src="/ui/avatar-opp.png" alt={match.opponent.displayName} className="player-avatar" />
          <div style={{ flex: 1 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <strong>{match.opponent.displayName}</strong>
              <span style={{ fontSize: '0.78rem', color: '#facc15' }}>★ {match.opponent.rankTier}</span>
            </div>
            <div style={{ fontSize: '0.84rem', fontWeight: 800 }}>
              {match.opponent.lifePoints.toLocaleString('vi-VN')} / {match.opponent.maxLifePoints.toLocaleString('vi-VN')} LP
            </div>
            <div className="lp-bar-track">
              <div className="lp-bar-fill-opp" style={{ width: `${oppLpPct}%` }} />
            </div>
          </div>
        </div>

        <div className="arena-center-badge">
          <div style={{ fontWeight: 900, fontSize: '0.96rem', letterSpacing: '0.05em' }}>HÓA HỌC CHIẾN THUẬT</div>
          <div style={{ fontSize: '0.72rem', color: '#facc15', fontWeight: 700, margin: '2px 0' }}>
            {match.mode === 'PrivateRoom' ? `PHÒNG ${match.roomCode ?? ''}` : match.mode} · BỘ CHUẨN V2.2
          </div>
          <div style={{ fontSize: '1.05rem', fontWeight: 900, color: '#fde68a' }}>⏱ {formatClock(matchSecondsLeft)}</div>
        </div>

        <div className="arena-counters">
          <div>
            <div style={{ fontSize: '0.7rem', color: '#93b4d8' }}>BỘ BÀI</div>
            <strong style={{ fontSize: '1.1rem' }}>{match.self.mainDeckCount}</strong>
          </div>
          <div>
            <div style={{ fontSize: '0.7rem', color: '#93b4d8' }}>MỘ</div>
            <strong style={{ fontSize: '1.1rem' }}>{String(match.self.graveyard.length).padStart(2, '0')}</strong>
          </div>
          <div>
            <div style={{ fontSize: '0.7rem', color: '#93b4d8' }}>EXTRA</div>
            <strong style={{ fontSize: '1.1rem', color: '#c084fc' }}>{match.self.extraDeckTotalCount}</strong>
          </div>
          <button type="button" className="btn btn-ghost" style={{ padding: '6px 10px', fontSize: '0.8rem' }} onClick={() => setPauseOpen(true)}>
            ⚙ Cài đặt
          </button>
        </div>
      </div>

      {/* Opponent Board: Deck/Grave + 5 Monster Slots + 2 Spell/Trap Slots */}
      <div className="board-row">
        <div className="deck-grave-col">
          <div className="field-slot">
            <span style={{ fontSize: '1.2rem', color: '#48c8fa' }}>⚛</span>
            <span style={{ fontSize: '0.68rem', fontWeight: 700 }}>BỘ · {match.opponent.mainDeckCount}</span>
          </div>
          <div className="field-slot">
            <span style={{ fontSize: '1.1rem' }}>🪦</span>
            <span style={{ fontSize: '0.68rem' }}>{match.opponent.graveyard.length} LÁ BỎ</span>
          </div>
        </div>

        <div className="monster-5-grid">
          {match.opponent.monsterSlots.map((slotCard, idx) => (
            <div
              key={idx}
              className={`field-slot ${slotCard ? 'occupied' : ''} ${slotCard && (targetingMode === 'attack' || targetingMode === 'spell') ? 'targetable' : ''}`}
              onClick={() => slotCard && void handleOpponentMonsterClick(slotCard)}
            >
              {slotCard ? (
                <CompactBattleCard
                  card={slotCard}
                  compactText={slotCard.position === 'Defense' ? 'THỦ' : 'CÔNG'}
                />
              ) : (
                <span style={{ fontSize: '1.4rem', opacity: 0.25, color: '#48c8fa' }}>⚛</span>
              )}
            </div>
          ))}
        </div>

        <div className="spell-2-grid">
          {match.opponent.spellTrapSlots.map((st, idx) => (
            <div key={idx} className={`field-slot spell-slot ${st ? 'occupied' : ''}`}>
              {st ? (
                <CompactBattleCard card={st} />
              ) : (
                <span style={{ fontSize: '0.68rem', color: '#c084fc', textAlign: 'center' }}>PHÉP/BẪY {idx + 1}</span>
              )}
            </div>
          ))}
        </div>
      </div>

      {/* Center Arena Divider */}
      <div className="arena-divider">
        <span>
          PHA: {match.currentPhase === 'Action' ? 'HÀNH ĐỘNG' : match.currentPhase === 'Battle' ? 'CHIẾN ĐẤU' : match.currentPhase}
        </span>
        <span>❯❯❯ KHU VỰC ĐẤU ❮❮❮</span>
        <div style={{ display: 'flex', gap: 8 }}>
          <button type="button" className="btn btn-ghost" style={{ padding: '3px 9px', fontSize: '0.75rem' }} onClick={() => void handleSaveMatch()}>
            Lưu JSON
          </button>
          <button
            type="button"
            className="btn btn-danger"
            style={{ padding: '3px 9px', fontSize: '0.75rem' }}
            onClick={() => void sendAction({ actionType: 'Forfeit' })}
          >
            Đầu hàng
          </button>
        </div>
      </div>

      {/* Feedback / Error strip */}
      {(errorMsg || feedback || saveNotice) && (
        <div
          role="status"
          style={{
            padding: '6px 12px',
            borderRadius: 8,
            fontSize: '0.84rem',
            fontWeight: 600,
            background: errorMsg ? 'rgba(185,28,28,0.35)' : 'rgba(15,72,130,0.45)',
            border: `1px solid ${errorMsg ? '#f87171' : '#48c8fa'}`,
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'center',
          }}
        >
          <span>{errorMsg ?? saveNotice ?? feedback}</span>
          {targetingMode !== 'none' && (
            <button type="button" className="btn btn-ghost" style={{ padding: '2px 8px', fontSize: '0.75rem' }} onClick={() => { setTargetingMode('none'); setPendingActionCard(null); }}>
              Hủy chọn mục tiêu
            </button>
          )}
        </div>
      )}

      {/* Self Board: Deck/Grave + 5 Monster Slots + 2 Spell/Trap Slots */}
      <div className="board-row">
        <div className="deck-grave-col">
          <div className="field-slot">
            <span style={{ fontSize: '1.2rem', color: '#48c8fa' }}>⚛</span>
            <span style={{ fontSize: '0.68rem', fontWeight: 700 }}>BỘ · {match.self.mainDeckCount}</span>
          </div>
          <div className="field-slot">
            <span style={{ fontSize: '1.1rem' }}>🪦</span>
            <span style={{ fontSize: '0.68rem' }}>{match.self.graveyard.length} LÁ BỎ</span>
          </div>
        </div>

        <div className="monster-5-grid">
          {match.self.monsterSlots.map((slotCard, idx) => (
            <div
              key={idx}
              className={`field-slot ${slotCard ? 'occupied' : ''}`}
              onClick={() => slotCard && void handleOwnMonsterClick(slotCard)}
            >
              {slotCard ? (
                <CompactBattleCard
                  card={slotCard}
                  selected={selectedBoardId === slotCard.instanceId}
                  compactText={slotCard.position === 'Defense' ? 'THỦ' : slotCard.hasAttackedThisTurn ? 'ĐÃ CÔNG' : 'CÔNG'}
                />
              ) : (
                <span style={{ fontSize: '1.4rem', opacity: 0.25, color: '#48c8fa' }}>⚛</span>
              )}
            </div>
          ))}
        </div>

        <div className="spell-2-grid">
          {match.self.spellTrapSlots.map((st, idx) => (
            <div
              key={idx}
              className={`field-slot spell-slot ${st ? 'occupied' : ''}`}
              onClick={() => {
                if (st && st.category === 'Spell' && isMyTurn && match.currentPhase === 'Action') {
                  void sendAction({ actionType: 'ActivateSpell', primaryCardInstanceId: st.instanceId }, 'place');
                }
              }}
            >
              {st ? (
                <CompactBattleCard card={st} compactText={st.isRevealed ? 'NGỬA' : 'ÚP'} />
              ) : (
                <span style={{ fontSize: '0.68rem', color: '#c084fc', textAlign: 'center' }}>BÀI PHÉP {idx + 1}</span>
              )}
            </div>
          ))}
        </div>
      </div>

      {/* Selected Board Card Helper Controls (Change Position / Board Effect / Inspect) */}
      {selectedBoardCard && (
        <div className="lab-panel" style={{ padding: '6px 12px', display: 'flex', flexWrap: 'wrap', gap: 8, alignItems: 'center' }}>
          <strong style={{ color: '#48c8fa' }}>{selectedBoardCard.name}:</strong>
          <button
            type="button"
            className="btn btn-ghost"
            style={{ padding: '4px 10px', fontSize: '0.8rem' }}
            disabled={!isMyTurn || match.currentPhase !== 'Action' || selectedBoardCard.hasChangedPositionThisTurn}
            onClick={() =>
              void sendAction(
                {
                  actionType: 'ChangePosition',
                  primaryCardInstanceId: selectedBoardCard.instanceId,
                  desiredPosition: selectedBoardCard.position === 'Attack' ? 'Defense' : 'Attack',
                },
                'click',
              )
            }
          >
            Đổi sang {selectedBoardCard.position === 'Attack' ? 'THỦ' : 'CÔNG'}
          </button>

          {selectedBoardCard.originalCode === 2 && (
            <button
              type="button"
              className="btn btn-primary"
              style={{ padding: '4px 10px', fontSize: '0.8rem' }}
              disabled={!isMyTurn || match.currentPhase !== 'Action'}
              onClick={() => {
                setPendingActionCard(selectedBoardCard);
                setTargetingMode('boardEffect');
                setFeedback('Chọn 1 lá Nguyên tố ở thế Công trên sân bạn để Oxi +200 ATK.');
              }}
            >
              Kích hoạt Oxi (+200 ATK)
            </button>
          )}

          {(selectedBoardCard.originalCode === 13 || selectedBoardCard.originalCode === 32) && (
            <button
              type="button"
              className="btn btn-primary"
              style={{ padding: '4px 10px', fontSize: '0.8rem' }}
              disabled={!isMyTurn || match.currentPhase !== 'Action'}
              onClick={() =>
                void sendAction(
                  { actionType: 'ActivateBoardEffect', primaryCardInstanceId: selectedBoardCard.instanceId },
                  'place',
                )
              }
            >
              {selectedBoardCard.originalCode === 13 ? 'Kích hoạt Lưu huỳnh (+200 ATK Fe)' : 'Kích hoạt NaOH Trung hòa HCl'}
            </button>
          )}

          <button
            type="button"
            className="btn btn-ghost"
            style={{ padding: '4px 10px', fontSize: '0.8rem' }}
            onClick={() => {
              const def = catalog.find((c) => c.id === selectedBoardCard.cardId);
              if (def) setInspectData(def);
            }}
          >
            Chi tiết &amp; Kiến thức
          </button>
        </div>
      )}

      {/* Bottom Dock: Player Box | Hand | 2x2 Action Buttons */}
      <div className="arena-bottom-dock">
        <div className="player-hud-box">
          <img src="/ui/avatar-player.png" alt={match.self.displayName} className="player-avatar" />
          <div style={{ flex: 1 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between' }}>
              <strong>{match.self.displayName} (BẠN)</strong>
              <span style={{ fontSize: '0.78rem', color: '#facc15' }}>★ {match.self.rankTier}</span>
            </div>
            <div style={{ fontSize: '0.84rem', fontWeight: 800 }}>
              {match.self.lifePoints.toLocaleString('vi-VN')} / {match.self.maxLifePoints.toLocaleString('vi-VN')} LP
            </div>
            <div className="lp-bar-track">
              <div className="lp-bar-fill-self" style={{ width: `${selfLpPct}%` }} />
            </div>
          </div>
        </div>

        <div>
          <div className="hand-fan">
            {match.self.hand.map((card) => (
              <div key={card.instanceId} className="hand-card-wrap">
                <CompactBattleCard
                  card={card}
                  selected={selectedHandId === card.instanceId}
                  onClick={() => {
                    setSelectedHandId((prev) => (prev === card.instanceId ? null : card.instanceId));
                    const def = catalog.find((c) => c.id === card.cardId);
                    if (def && selectedHandId === card.instanceId) setInspectData(def);
                  }}
                />
              </div>
            ))}
          </div>
          <div style={{ textAlign: 'center', fontSize: '0.74rem', color: '#93b4d8' }}>
            BÀI TRÊN TAY ({match.self.hand.length}) · Nhấn 1 lần để chọn, nhấn lần 2 xem chi tiết · Thế đặt:{' '}
            <button
              type="button"
              className="btn btn-ghost"
              style={{ padding: '1px 7px', fontSize: '0.72rem' }}
              onClick={() => setPlacePosition((p) => (p === 'Attack' ? 'Defense' : 'Attack'))}
            >
              {placePosition === 'Attack' ? 'CÔNG' : 'THỦ'}
            </button>
          </div>
        </div>

        <div>
          <div className="action-2x2">
            <button
              type="button"
              className="btn btn-primary"
              disabled={!isMyTurn || match.currentPhase !== 'Action' || submitting}
              onClick={() => void handlePlaceOrUseHandCard()}
            >
              ĐẶT BÀI
            </button>
            <button
              type="button"
              className="btn btn-purple"
              disabled={!isMyTurn || match.currentPhase !== 'Action' || submitting}
              onClick={() => setSynthOpen(true)}
            >
              TỔNG HỢP
            </button>
            <button
              type="button"
              className="btn btn-danger"
              disabled={!isMyTurn || submitting}
              onClick={() => void handleAttackButton()}
            >
              {match.currentPhase === 'Action' ? 'PHA TẤN CÔNG' : 'TẤN CÔNG'}
            </button>
            <button
              type="button"
              className="btn btn-amber"
              disabled={!isMyTurn || submitting}
              onClick={() => void sendAction({ actionType: 'EndTurn' }, 'click')}
            >
              KẾT THÚC LƯỢT
            </button>
          </div>
          <div style={{ fontSize: '0.72rem', color: '#93b4d8', marginTop: 4, textAlign: 'right' }}>
            Nguyên tố: {match.self.elementsPlacedThisTurn}/1 · Phép/Bẫy: {match.self.spellsActivatedThisTurn}/1 · Thử Thách: {match.self.challengesUsedInMatch}/3
          </div>
        </div>
      </div>

      {/* Footer matching Figma 4:2 */}
      <div className="arena-footer">
        <span style={{ color: '#fde68a' }}>! Mô phỏng học tập — Không tự thực hiện thí nghiệm hóa học.</span>
        <strong style={{ color: isMyTurn ? '#22c55e' : '#facc15' }}>
          LƯỢT {String(match.turnNumber).padStart(2, '0')} · {isMyTurn ? 'LƯỢT CỦA BẠN' : 'LƯỢT ĐỐI THỦ'}
        </strong>
        <strong className={turnSecondsLeft <= 10 ? 'timer-urgent' : ''} style={{ color: turnSecondsLeft <= 10 ? '#f87171' : '#facc15' }}>
          THỜI GIAN LƯỢT: ⏱ {turnSecondsLeft} GIÂY
        </strong>
      </div>

      {/* Modals & Overlays */}
      <SynthesisModal
        open={synthOpen}
        match={match}
        catalog={catalog}
        submitting={submitting}
        onClose={() => setSynthOpen(false)}
        onConfirm={(compoundCardId, ingredientIds, balanceId, targetCardId) => {
          setSynthOpen(false);
          void sendAction(
            {
              actionType: 'SynthesizeCompound',
              targetCompoundCardId: compoundCardId,
              ingredientInstanceIds: ingredientIds,
              balanceInstanceId: balanceId,
              targetCardInstanceId: targetCardId,
            },
            'synthesize',
          );
        }}
      />

      <ChallengeModal
        challenge={match.activeChallenge}
        selfPlayerId={match.self.playerId}
        submitting={submitting}
        onSubmitAnswer={(optIdx) =>
          void sendAction(
            {
              actionType: 'AnswerChallenge',
              selectedAnswerIndex: optIdx,
            },
            'correct',
          )
        }
      />

      <CardDetailModal card={inspectData} onClose={() => setInspectData(null)} />

      {/* Pause / Settings Overlay */}
      <ModalDialog open={pauseOpen} title="CÀI ĐẶT TRONG TRẬN & HƯỚNG DẪN" onClose={() => setPauseOpen(false)}>
        <div style={{ display: 'grid', gap: 12 }}>
          <div className="lab-panel" style={{ padding: 12, fontSize: '0.88rem', color: '#fde68a' }}>
            Lưu ý trận Online: Đồng hồ 60 giây/lượt và 30 phút/trận phía server vẫn tiếp tục chạy để đảm bảo công bằng.
          </div>
          <label style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
            <input
              type="checkbox"
              checked={audioManager.getSettings().bgmEnabled}
              onChange={(e) => {
                const cur = audioManager.getSettings();
                audioManager.updateSettings({ ...cur, bgmEnabled: e.target.checked });
              }}
            />
            <span>Bật nhạc nền (BGM)</span>
          </label>
          <label style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
            <input
              type="checkbox"
              checked={audioManager.getSettings().sfxEnabled}
              onChange={(e) => {
                const cur = audioManager.getSettings();
                audioManager.updateSettings({ ...cur, sfxEnabled: e.target.checked });
              }}
            />
            <span>Bật hiệu ứng âm thanh (SFX)</span>
          </label>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 10 }}>
            <button type="button" className="btn btn-ghost" onClick={() => setPauseOpen(false)}>
              Tiếp tục đấu
            </button>
          </div>
        </div>
      </ModalDialog>

      {/* Match Result & Rematch Modal */}
      <ModalDialog
        open={match.status === 'Completed'}
        title={
          match.winnerPlayerId === match.self.playerId
            ? 'CHIẾN THẮNG!'
            : match.winnerPlayerId === null
              ? 'TRẬN ĐẤU HÒA'
              : 'THẤT BẠI'
        }
        closeDisabled
      >
        <div style={{ display: 'grid', gap: 14 }}>
          <div className="lab-panel" style={{ padding: 14, display: 'flex', justifyContent: 'space-around', textAlign: 'center' }}>
            <div>
              <div style={{ fontSize: '0.8rem', color: '#93b4d8' }}>{match.self.displayName}</div>
              <div style={{ fontSize: '1.4rem', fontWeight: 900, color: '#22c55e' }}>{match.self.lifePoints} LP</div>
            </div>
            <div>
              <div style={{ fontSize: '0.8rem', color: '#93b4d8' }}>Tổng số lượt</div>
              <div style={{ fontSize: '1.4rem', fontWeight: 900 }}>{match.turnNumber}</div>
            </div>
            <div>
              <div style={{ fontSize: '0.8rem', color: '#93b4d8' }}>{match.opponent.displayName}</div>
              <div style={{ fontSize: '1.4rem', fontWeight: 900, color: '#ef4444' }}>{match.opponent.lifePoints} LP</div>
            </div>
          </div>

          <div className="lab-panel" style={{ padding: 12, maxHeight: 180, overflowY: 'auto', fontSize: '0.84rem' }}>
            <div style={{ fontWeight: 800, color: '#48c8fa', marginBottom: 6 }}>Nhật ký diễn biến:</div>
            {match.recentLogs.map((log) => (
              <div key={log.sequence} style={{ padding: '3px 0' }}>
                <strong>[L{log.turnNumber}]</strong> {log.actionSummary}
              </div>
            ))}
          </div>

          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 10 }}>
            <button type="button" className="btn btn-ghost" onClick={onExitToMenu}>
              Về Menu chính
            </button>
            <button
              type="button"
              className="btn btn-primary"
              onClick={async () => {
                const freshMatch = await api.rematch(match.matchId);
                setSelectedHandId(null);
                setSelectedBoardId(null);
                setFeedback(null);
                setErrorMsg(null);
                onMatchReplaced(freshMatch);
              }}
            >
              Chơi lại / Rematch
            </button>
          </div>
        </div>
      </ModalDialog>
    </div>
  );
}

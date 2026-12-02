import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, ApiError } from '../services/apiClient';
import { audioService } from '../services/audioService';
import { signalRClient } from '../services/signalRClient';
import type {
  BattlePosition,
  CardDefinitionDto,
  CardInstanceViewDto,
  ChallengeOutcomeDto,
  CombatClashDto,
  CommandRequestDto,
  MatchSnapshotDto,
} from '../types/api';
import { FieldMonsterCard, HandMiniCard } from '../components/ChemCard';
import { SynthesisModal } from '../components/SynthesisModal';
import { ChallengeQuestionModal } from '../components/ChallengeQuestionModal';
import { CardDetailModal } from '../components/CardDetailModal';
import { SettingsPauseModal } from '../components/SettingsPauseModal';
import { CombatClashOverlay } from '../components/CombatClashOverlay';

function formatClock(totalSeconds: number): string {
  const s = Math.max(0, Math.floor(totalSeconds));
  const mm = String(Math.floor(s / 60)).padStart(2, '0');
  const ss = String(s % 60).padStart(2, '0');
  return `${mm}:${ss}`;
}

function formatModeBadge(mode: string): string {
  switch (mode) {
    case 'QuickMatch':
      return 'ĐẤU NHANH 1V1 · BỘ CHUẨN';
    case 'PrivateRoom':
      return 'PHÒNG RIÊNG 1V1 · BỘ CHUẨN';
    case 'PracticeAiHard':
      return 'LUYỆN AI HARD · BỘ CHUẨN';
    default:
      return 'LUYỆN AI EASY · BỘ CHUẨN';
  }
}

function formatPhaseVi(phase: string): string {
  switch (phase) {
    case 'Draw':
      return 'RÚT BÀI';
    case 'Action':
      return 'HÀNH ĐỘNG';
    case 'ChallengePending':
      return 'THỬ THÁCH';
    case 'Battle':
      return 'CHIẾN ĐẤU';
    case 'End':
      return 'KẾT LƯỢT';
    case 'Finished':
      return 'KẾT THÚC';
    default:
      return phase.toUpperCase();
  }
}

export function MatchArenaPage() {
  const { matchId = '' } = useParams();
  const navigate = useNavigate();

  const [snapshot, setSnapshot] = useState<MatchSnapshotDto | null>(null);
  const [catalogMap, setCatalogMap] = useState<Map<string, CardDefinitionDto>>(new Map());
  const [selectedHandId, setSelectedHandId] = useState<string | null>(null);
  const [selectedFieldId, setSelectedFieldId] = useState<string | null>(null);
  const [playPosition, setPlayPosition] = useState<BattlePosition>('Attack');
  const [targetingMode, setTargetingMode] = useState<'none' | 'attack' | 'acidSpell' | 'electrolysis' | 'allyBoost' | 'litmus'>('none');

  const [showSynthesis, setShowSynthesis] = useState(false);
  const [showSettings, setShowSettings] = useState(false);
  const [showGuideModal, setShowGuideModal] = useState(false);
  const [showLogDrawer, setShowLogDrawer] = useState(false);
  const [graveModalOwner, setGraveModalOwner] = useState<'viewer' | 'opponent' | null>(null);
  const [inspectCard, setInspectCard] = useState<CardDefinitionDto | null>(null);
  const [dismissedOutcomeKey, setDismissedOutcomeKey] = useState<string | null>(null);
  const [activeClash, setActiveClash] = useState<CombatClashDto | null>(null);

  const [toast, setToast] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [matchSec, setMatchSec] = useState(1800);
  const [turnSec, setTurnSec] = useState(60);
  const [aiDelaySec, setAiDelaySec] = useState(0);

  // Hiệu ứng bộ đếm LP chạy mượt kiểu Yu-Gi-Oh! + popup +/- LP + rung HUD + Banner giao chiến
  const [displayMyLp, setDisplayMyLp] = useState<number>(4000);
  const [displayOppLp, setDisplayOppLp] = useState<number>(4000);
  const [myLpFx, setMyLpFx] = useState<{ delta: number; key: number } | null>(null);
  const [oppLpFx, setOppLpFx] = useState<{ delta: number; key: number } | null>(null);
  const prevSnapRef = useRef<MatchSnapshotDto | null>(null);
  const lastClashEventIdRef = useRef<number>(0);
  const lastChallengeIdRef = useRef<string | null>(null);

  const animateLpRoll = useCallback((from: number, to: number, setter: (val: number) => void) => {
    if (from === to) {
      setter(to);
      return;
    }
    const duration = Math.min(720, Math.max(320, Math.abs(to - from) * 0.45));
    const start = performance.now();
    const tick = (now: number) => {
      const t = Math.min(1, (now - start) / duration);
      const eased = 1 - Math.pow(1 - t, 3);
      setter(Math.round(from + (to - from) * eased));
      if (t < 1) {
        requestAnimationFrame(tick);
      }
    };
    requestAnimationFrame(tick);
  }, []);

  const applySnapshot = useCallback(
    (next: MatchSnapshotDto) => {
      const prev = prevSnapRef.current;
      if (prev && prev.matchId === next.matchId && prev.version > next.version) {
        return;
      }

      if (!prev || prev.matchId !== next.matchId) {
        setDisplayMyLp(next.viewer.lifePoints);
        setDisplayOppLp(next.opponent.lifePoints);
        lastClashEventIdRef.current = next.lastCombatClash?.eventId ?? 0;
        lastChallengeIdRef.current = next.activeChallenge?.challengeInstanceId ?? null;
      } else if (next.version > prev.version) {
        const myDelta = next.viewer.lifePoints - prev.viewer.lifePoints;
        const oppDelta = next.opponent.lifePoints - prev.opponent.lifePoints;

        if (myDelta !== 0) {
          animateLpRoll(prev.viewer.lifePoints, next.viewer.lifePoints, setDisplayMyLp);
          const fxKey = Date.now();
          setMyLpFx({ delta: myDelta, key: fxKey });
          window.setTimeout(() => setMyLpFx((cur) => (cur?.key === fxKey ? null : cur)), 1400);
        }
        if (oppDelta !== 0) {
          animateLpRoll(prev.opponent.lifePoints, next.opponent.lifePoints, setDisplayOppLp);
          const fxKey = Date.now() + 1;
          setOppLpFx({ delta: oppDelta, key: fxKey });
          window.setTimeout(() => setOppLpFx((cur) => (cur?.key === fxKey ? null : cur)), 1400);
        }

        // 1. Phát Banner Giao Chiến TẤN CÔNG! (2 lá thẻ + số điểm LP bị trừ + chuỗi âm thanh đồng bộ)
        let clashTriggered = false;
        if (next.lastCombatClash && next.lastCombatClash.eventId > lastClashEventIdRef.current) {
          lastClashEventIdRef.current = next.lastCombatClash.eventId;
          clashTriggered = true;
          setActiveClash(next.lastCombatClash);
          audioService.playAttackClash(
            next.lastCombatClash.damageToDefenderLp,
            next.lastCombatClash.damageToAttackerLp,
            next.lastCombatClash.attackerDestroyed || next.lastCombatClash.defenderDestroyed
          );
        }

        // 2. Tự động báo âm thanh & thông báo khi rút trúng lá Thử Thách Hóa Học (1/52 câu hỏi)
        if (next.activeChallenge && next.activeChallenge.challengeInstanceId !== lastChallengeIdRef.current) {
          lastChallengeIdRef.current = next.activeChallenge.challengeInstanceId;
          audioService.playSfx('challengeOpen');
          setToast('❓ Rút trúng lá Thử Thách Hóa Học! Trả lời đúng câu hỏi trong 20 giây để cộng +300 LP!');
        } else if (!next.activeChallenge) {
          lastChallengeIdRef.current = null;
        }

        // 3. Phát SFX trừ LP (khi bị trừ từ Bài phép Axit loãng...) hoặc hồi LP (Thử Thách đúng)
        if (!clashTriggered) {
          if (oppDelta < 0) {
            window.setTimeout(() => audioService.playLpDrain(Math.abs(oppDelta)), 110);
          } else if (myDelta < 0) {
            window.setTimeout(() => audioService.playLpDrain(Math.abs(myDelta)), 110);
          }
        }
        if (myDelta > 0 || oppDelta > 0) {
          window.setTimeout(() => audioService.playSfx('lpHeal'), 140);
        }

        // 4. Phân tích log mới để phát SFX phản ứng Bẫy, nước đi Đối thủ / AI
        const prevMaxSeq = prev.recentLogs.length > 0 ? prev.recentLogs[prev.recentLogs.length - 1].sequenceNumber : 0;
        const newLogs = next.recentLogs.filter((l) => l.sequenceNumber > prevMaxSeq);

        if (newLogs.some((l) => l.summaryVi.includes('Bẫy ') || l.summaryVi.includes('hóa giải'))) {
          window.setTimeout(() => audioService.playSfx('trapTrigger'), 60);
        }

        const oppLogs = newLogs.filter((l) => l.actorPlayerId === next.opponent.playerId);
        if (oppLogs.length > 0 && !clashTriggered) {
          const lastOpp = oppLogs[oppLogs.length - 1];
          if (lastOpp.actionType === 'Attack') audioService.playSfx('attack');
          else if (lastOpp.actionType === 'Synthesize') audioService.playSfx('synthesize');
          else if (lastOpp.actionType === 'SetTrap') audioService.playSfx('trapSet');
          else if (lastOpp.actionType === 'PlayElement') audioService.playSfx('cardPlace');
          else if (lastOpp.actionType === 'ActivateSpell') {
            audioService.playSfx(lastOpp.summaryVi.includes('Axit') ? 'acidSizzle' : 'spellCast');
          }
        }

        // 5. Âm thanh kết quả Thử Thách 20s (chính xác theo Đúng / Sai)
        if (
          next.lastChallengeOutcome &&
          (!prev.lastChallengeOutcome ||
            next.viewer.challengesUsedThisMatch !== prev.viewer.challengesUsedThisMatch ||
            next.lastChallengeOutcome.questionCode !== prev.lastChallengeOutcome.questionCode)
        ) {
          audioService.playSfx(next.lastChallengeOutcome.isCorrect ? 'challengeCorrect' : 'challengeWrong');
        }

        // 6. Âm thanh chuyển lượt về phía bạn + rút bài
        if (
          next.status === 'InProgress' &&
          next.activePlayerId === next.viewer.playerId &&
          (prev.activePlayerId !== next.viewer.playerId || next.turnNumber > prev.turnNumber)
        ) {
          window.setTimeout(() => audioService.playSfx('turnStart'), 180);
          if (!next.activeChallenge) {
            window.setTimeout(() => audioService.playSfx('cardDraw'), 320);
          }
        }

        if (prev.status !== 'Finished' && next.status === 'Finished') {
          const won = next.winnerPlayerId === next.viewer.playerId;
          window.setTimeout(() => audioService.playSfx(won ? 'victory' : 'defeat'), 260);
        }
      }

      prevSnapRef.current = next;
      setSnapshot(next);
      setMatchSec(next.matchRemainingSeconds);
      setTurnSec(next.turnRemainingSeconds);
      setAiDelaySec(next.aiAttackPending ? Math.max(1, next.aiAttackDelaySeconds || 5) : 0);
    },
    [animateLpRoll]
  );

  useEffect(() => {
    void api.getCards().then((cards) => {
      const m = new Map<string, CardDefinitionDto>();
      for (const c of cards) m.set(c.cardCode, c);
      setCatalogMap(m);
    });
  }, []);

  useEffect(() => {
    if (!matchId) return;
    let mounted = true;
    setSelectedHandId(null);
    setSelectedFieldId(null);
    setTargetingMode('none');
    setError(null);

    void api
      .getMatchSnapshot(matchId)
      .then((snap) => {
        if (mounted) applySnapshot(snap);
      })
      .catch((ex) => {
        if (mounted) setError(ex instanceof ApiError ? ex.message : 'Không tải được dữ liệu trận đấu.');
      });

    void signalRClient.joinMatchChannel(matchId).catch(() => {
      // Fallback REST still works seamlessly
    });

    const offSnap = signalRClient.onMatchSnapshot((snap) => {
      if (snap.matchId === matchId) applySnapshot(snap);
    });
    const offEvent = signalRClient.onGameEvent((ev) => {
      if (ev.matchId === matchId) setToast(ev.summaryVi);
    });

    return () => {
      mounted = false;
      offSnap();
      offEvent();
    };
  }, [matchId, applySnapshot]);

  // Đồng hồ đếm ngược 5s khi AI đã đặt bài xong và đang chuẩn bị tấn công + tự đồng bộ snapshot sau 5s
  useEffect(() => {
    if (!snapshot || !snapshot.aiAttackPending || snapshot.status !== 'InProgress') return;
    let active = true;
    const tick = window.setInterval(() => {
      setAiDelaySec((prev) => Math.max(0, prev - 1));
    }, 1000);
    const poll = window.setInterval(() => {
      if (!active) return;
      void api
        .getMatchSnapshot(snapshot.matchId)
        .then((nextSnap) => {
          if (active) applySnapshot(nextSnap);
        })
        .catch((ex) => {
          if (ex instanceof ApiError && (ex.status === 400 || ex.status === 404)) {
            active = false;
            window.clearInterval(tick);
            window.clearInterval(poll);
            setError(ex.message);
          }
        });
    }, 1300);
    return () => {
      active = false;
      window.clearInterval(tick);
      window.clearInterval(poll);
    };
  }, [snapshot?.matchId, snapshot?.aiAttackPending, snapshot?.status, applySnapshot]);

  // Local smooth 1s clock + urgency timer tick (<= 10s) + resync đúng thời điểm 1 -> 0 (tránh spam API)
  useEffect(() => {
    if (!snapshot || snapshot.status !== 'InProgress') return;
    let active = true;
    const viewerTurn = snapshot.activePlayerId === snapshot.viewer.playerId;
    const t = window.setInterval(() => {
      if (!active) return;
      setMatchSec((v) => Math.max(0, v - 1));
      setTurnSec((v) => {
        if (v <= 0) return 0;
        const nextVal = v - 1;
        if (viewerTurn && nextVal > 0 && nextVal <= 10) {
          audioService.playSfx('timerTick');
        }
        if (v === 1) {
          void api
            .getMatchSnapshot(snapshot.matchId)
            .then((nextSnap) => {
              if (active) applySnapshot(nextSnap);
            })
            .catch((ex) => {
              if (ex instanceof ApiError && (ex.status === 400 || ex.status === 404)) {
                active = false;
                window.clearInterval(t);
                setError(ex.message);
              }
            });
          return 0;
        }
        return nextVal;
      });
    }, 1000);
    return () => {
      active = false;
      window.clearInterval(t);
    };
  }, [snapshot, applySnapshot]);

  const sendCommand = async (cmd: CommandRequestDto, sfx?: Parameters<typeof audioService.playSfx>[0]) => {
    if (!snapshot) return;
    audioService.startBgmOnInteraction();
    setBusy(true);
    setError(null);
    try {
      const updated = await api.submitCommand(snapshot.matchId, cmd);
      if (sfx) audioService.playSfx(sfx);
      applySnapshot(updated);
      setSelectedHandId(null);
      setSelectedFieldId(null);
      setTargetingMode('none');
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Thao tác không hợp lệ.');
    } finally {
      setBusy(false);
    }
  };

  const isViewerActiveTurn = snapshot ? snapshot.activePlayerId === snapshot.viewer.playerId : false;
  const isMyTurn = snapshot ? isViewerActiveTurn && snapshot.status === 'InProgress' : false;

  const selectedHandCard = useMemo(
    () => snapshot?.viewer.hand.find((c) => c.instanceId === selectedHandId) || null,
    [snapshot, selectedHandId]
  );

  const selectedFieldCard = useMemo(
    () => snapshot?.viewer.monsterSlots.find((s) => s.card?.instanceId === selectedFieldId)?.card || null,
    [snapshot, selectedFieldId]
  );

  const visibleOutcome: ChallengeOutcomeDto | null = useMemo(() => {
    if (!snapshot?.lastChallengeOutcome) return null;
    const key = `${snapshot.matchId}_${snapshot.lastChallengeOutcome.questionCode}_${snapshot.viewer.challengesUsedThisMatch}`;
    return dismissedOutcomeKey === key ? null : snapshot.lastChallengeOutcome;
  }, [snapshot, dismissedOutcomeKey]);

  const inspectByCode = (cardCode: string) => {
    const def = catalogMap.get(cardCode);
    if (def) setInspectCard(def);
  };

  const handlePlaySelectedHand = async (preferredSlotIndex?: number) => {
    if (!snapshot || !selectedHandCard || !isMyTurn) return;

    if (selectedHandCard.category === 'Element') {
      await sendCommand(
        {
          commandType: 'PlayElement',
          cardInstanceId: selectedHandCard.instanceId,
          preferredPosition: playPosition,
          fieldSlotIndex: preferredSlotIndex,
        },
        'cardPlace'
      );
      return;
    }

    if (selectedHandCard.category === 'Trap') {
      await sendCommand(
        {
          commandType: 'SetTrap',
          cardInstanceId: selectedHandCard.instanceId,
          fieldSlotIndex: preferredSlotIndex,
        },
        'trapSet'
      );
      return;
    }

    if (selectedHandCard.category === 'Challenge') {
      await sendCommand({ commandType: 'ActivateChallenge', cardInstanceId: selectedHandCard.instanceId }, 'challengeOpen');
      return;
    }

    if (selectedHandCard.category === 'Balance') {
      audioService.playSfx('click');
      setShowSynthesis(true);
      return;
    }

    if (selectedHandCard.category === 'Spell') {
      // Axit loãng (18): chỉ chọn mục tiêu kim loại trước H đang NGỬA trên sân đối thủ
      if (selectedHandCard.sourceCardId === 18) {
        const validOpp = snapshot.opponent.monsterSlots
          .filter((s) => s.card && !s.card.isFaceDown && ['Mg', 'Al', 'Zn', 'Fe'].includes(s.card.formula))
          .map((s) => s.card!);
        if (validOpp.length > 1) {
          audioService.playSfx('cardSelect');
          setTargetingMode('acidSpell');
          setToast('Chọn 1 lá kim loại đứng trước H (Mg, Al, Zn, Fe) trên sân đối thủ cho Axit loãng.');
          return;
        }
        await sendCommand(
          {
            commandType: 'ActivateSpell',
            cardInstanceId: selectedHandCard.instanceId,
            targetCardInstanceId: validOpp[0]?.instanceId,
          },
          'acidSizzle'
        );
        return;
      }

      // Điện phân (19): chọn hợp chất của mình -> âm thanh phóng điện tách phân tử
      if (selectedHandCard.sourceCardId === 19) {
        const ownCompounds = snapshot.viewer.monsterSlots.filter((s) => s.card?.category === 'Compound').map((s) => s.card!);
        if (ownCompounds.length > 1) {
          audioService.playSfx('cardSelect');
          setTargetingMode('electrolysis');
          setToast('Chọn 1 Hợp chất của bạn trên sân để Điện phân hoàn trả nguyên liệu.');
          return;
        }
        await sendCommand(
          {
            commandType: 'ActivateSpell',
            cardInstanceId: selectedHandCard.instanceId,
            targetCardInstanceId: ownCompounds[0]?.instanceId,
          },
          'electrolysisZap'
        );
        return;
      }

      // Quỳ tím (20): nếu đối thủ úp từ 2 lá Phép/Bẫy trở lên trên 5 ô, cho phép chọn ô cần kiểm tra
      if (selectedHandCard.sourceCardId === 20) {
        const oppTraps = snapshot.opponent.spellTrapSlots.filter((s) => s.card && s.card.isFaceDown).map((s) => s.card!);
        if (oppTraps.length > 1) {
          audioService.playSfx('cardSelect');
          setTargetingMode('litmus');
          setToast('Chọn 1 lá Bài Phép/Bẫy đang úp trên 5 ô của đối thủ để Quỳ tím kiểm tra.');
          return;
        }
        await sendCommand(
          {
            commandType: 'ActivateSpell',
            cardInstanceId: selectedHandCard.instanceId,
            targetCardInstanceId: oppTraps[0]?.instanceId,
          },
          'spellCast'
        );
        return;
      }

      // Đun nóng (17), Sơn bảo vệ (21)
      await sendCommand({ commandType: 'ActivateSpell', cardInstanceId: selectedHandCard.instanceId }, 'spellCast');
    }
  };

  const handleAttackButton = async () => {
    if (!snapshot || !isMyTurn) return;

    if (snapshot.viewer.attacksUsedThisTurn >= 1) {
      setError('Quy định: Mỗi lượt chỉ được tấn công tối đa 1 lần.');
      return;
    }

    const attacker =
      selectedFieldCard ||
      snapshot.viewer.monsterSlots.find(
        (s) => s.card && s.card.position === 'Attack' && !s.card.hasAttackedThisTurn && !s.card.cannotAttackNextTurn
      )?.card;

    if (!attacker) {
      setError('Chọn 1 lá Nguyên tố/Hợp chất ở thế Công chưa tấn công trên sân của bạn.');
      return;
    }

    setSelectedFieldId(attacker.instanceId);
    const oppMonsters = snapshot.opponent.monsterSlots.filter((s) => s.card).map((s) => s.card!);
    const isSodium = attacker.sourceCardId === 4;
    const canDirect = oppMonsters.length === 0 || (isSodium && oppMonsters.every((m) => !m.isFaceDown && m.sourceCardId === 26));

    if (canDirect) {
      await sendCommand({ commandType: 'Attack', cardInstanceId: attacker.instanceId });
      return;
    }

    setTargetingMode('attack');
    setToast(`Chọn mục tiêu trên sân đối thủ cho ${attacker.name} (${attacker.effectiveAtk} ATK) — 1 lần tấn công/lượt!`);
  };

  const handleOpponentCardClick = async (target: CardInstanceViewDto) => {
    const isHiddenOpp = target.isFaceDown && target.cardCode === 'HIDDEN';

    if (!snapshot || !isMyTurn) {
      if (!isHiddenOpp) inspectByCode(target.cardCode);
      return;
    }

    if (targetingMode === 'attack' && selectedFieldId) {
      await sendCommand({
        commandType: 'Attack',
        cardInstanceId: selectedFieldId,
        targetCardInstanceId: target.instanceId,
      });
      return;
    }

    if (targetingMode === 'acidSpell' && selectedHandId) {
      await sendCommand(
        { commandType: 'ActivateSpell', cardInstanceId: selectedHandId, targetCardInstanceId: target.instanceId },
        'acidSizzle'
      );
      return;
    }

    if (!isHiddenOpp) {
      inspectByCode(target.cardCode);
    }
  };

  const handleOwnFieldCardClick = async (card: CardInstanceViewDto) => {
    if (targetingMode === 'electrolysis' && selectedHandId) {
      await sendCommand(
        { commandType: 'ActivateSpell', cardInstanceId: selectedHandId, targetCardInstanceId: card.instanceId },
        'electrolysisZap'
      );
      return;
    }
    if (targetingMode === 'allyBoost' && selectedFieldId) {
      await sendCommand(
        { commandType: 'ActivateCardEffect', cardInstanceId: selectedFieldId, targetCardInstanceId: card.instanceId },
        'spellCast'
      );
      return;
    }

    audioService.playSfx('cardSelect');
    setTargetingMode('none');
    setSelectedHandId(null);
    setSelectedFieldId((prev) => (prev === card.instanceId ? null : card.instanceId));
  };

  const handleRematch = async () => {
    if (!snapshot) return;
    setBusy(true);
    try {
      const fresh = await api.rematch(snapshot.matchId);
      setDismissedOutcomeKey(null);
      navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${fresh.matchId}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể tạo trận đấu lại.');
    } finally {
      setBusy(false);
    }
  };

  if (!snapshot) {
    return (
      <div className="arena-root" style={{ alignItems: 'center', justifyContent: 'center', padding: 30 }}>
        {error ? (
          <div className="lab-panel" style={{ maxWidth: 460 }}>
            <div className="error-banner">{error}</div>
            <button className="btn btn-primary" onClick={() => navigate('/dau-tri-the-bai-hoa-hoc')}>
              ← Về trang chủ
            </button>
          </div>
        ) : (
          <div className="lab-panel">⚛ Đang tải bàn đấu Hóa Học Chiến Thuật...</div>
        )}
      </div>
    );
  }

  const oppLpPct = Math.min(100, (displayOppLp / snapshot.opponent.maxLifePoints) * 100);
  const myLpPct = Math.min(100, (displayMyLp / snapshot.viewer.maxLifePoints) * 100);
  const canActivateSelectedFieldEffect =
    selectedFieldCard && [2, 13, 32].includes(selectedFieldCard.sourceCardId) && isMyTurn && snapshot.currentPhase === 'Action';

  return (
    <div className="arena-root">
      <div className="arena-stage">
        {/* ROW 1: TOP HUD (Figma 4:4) */}
        <div className="arena-top-hud">
          {/* Opponent HUD */}
          <div
            className={`hud-player-box opponent ${
              snapshot.activePlayerId === snapshot.opponent.playerId && snapshot.status === 'InProgress' ? 'active-turn' : ''
            } ${oppLpFx ? (oppLpFx.delta < 0 ? 'lp-hit' : 'lp-heal') : ''} ${
              snapshot.opponent.lifePoints > 0 && snapshot.opponent.lifePoints <= 1000 ? 'low-lp-danger' : ''
            }`}
          >
            {oppLpFx && (
              <span key={oppLpFx.key} className={`lp-delta-popup ${oppLpFx.delta < 0 ? 'damage' : 'heal'}`}>
                {oppLpFx.delta > 0 ? `+${oppLpFx.delta.toLocaleString('vi-VN')}` : oppLpFx.delta.toLocaleString('vi-VN')} LP
              </span>
            )}
            <img
              className="hud-avatar"
              src={`/assets/arena/${snapshot.opponent.avatarKey || 'avatar-opponent'}.png`}
              alt={snapshot.opponent.displayName}
            />
            <div className="hud-info">
              <div className="hud-name-row">
                <span className="hud-name">{snapshot.opponent.displayName}</span>
                <span style={{ fontSize: 10, color: snapshot.opponent.isConnected ? '#36f28e' : '#ff8c88' }}>
                  ● {snapshot.opponent.isAi ? 'AI' : snapshot.opponent.isConnected ? 'Online' : 'Mất kết nối'}
                </span>
              </div>
              <div className="hud-rank-row">
                <span className="hud-rank">
                  <img src="/assets/arena/icon-star.svg" alt="" width={13} height={13} />
                  {snapshot.opponent.rankTier}
                </span>
                <span className="hud-lp-text">
                  {displayOppLp.toLocaleString('vi-VN')} / {snapshot.opponent.maxLifePoints.toLocaleString('vi-VN')} LP
                </span>
              </div>
              <div className="lp-track opp">
                <div className="lp-fill opp" style={{ width: `${oppLpPct}%` }} />
              </div>
            </div>
          </div>

          {/* Center Title + Mode + 30:00 Clock */}
          <div className="hud-center-banner">
            <div className="hud-game-title">HÓA HỌC CHIẾN THUẬT</div>
            <div className="hud-mode-pill">{formatModeBadge(snapshot.mode)}</div>
            <div className="hud-match-clock">
              <img src="/assets/arena/icon-clock.svg" alt="" width={19} height={19} />
              <span>{formatClock(matchSec)}</span>
            </div>
          </div>

          {/* Right Deck Counters + Quick Menu */}
          <div className="hud-deck-summary">
            <div className="hud-pile-stat">
              <img src="/assets/arena/icon-deck.svg" alt="" />
              <div>
                <div className="hud-pile-label">BỘ BÀI</div>
                <div className="hud-pile-val">{String(snapshot.viewer.mainDeckCount).padStart(2, '0')}</div>
              </div>
            </div>
            <div className="hud-pile-stat" style={{ cursor: 'pointer' }} onClick={() => setGraveModalOwner('viewer')}>
              <img src="/assets/arena/icon-grave.svg" alt="" />
              <div>
                <div className="hud-pile-label">MỘ</div>
                <div className="hud-pile-val">{String(snapshot.viewer.graveyard.length).padStart(2, '0')}</div>
              </div>
            </div>
            <div className="hud-pile-stat" style={{ cursor: 'pointer' }} onClick={() => setShowSynthesis(true)}>
              <img src="/assets/arena/icon-star.svg" alt="" />
              <div>
                <div className="hud-pile-label">EXTRA</div>
                <div className="hud-pile-val">{String(snapshot.viewer.extraDeckCount).padStart(2, '0')}</div>
              </div>
            </div>
            <button className="btn btn-ghost btn-sm" onClick={() => setShowSettings(true)} title="Cài đặt / Tạm dừng / Lưu JSON">
              ⚙
            </button>
          </div>
        </div>

        {snapshot.aiAttackPending && (
          <div className="ai-delay-banner">
            <span>
              🤖 <strong>{snapshot.opponent.displayName}</strong> đã đặt bài lên sân — chuẩn bị tấn công sau{' '}
              <strong className="ai-delay-sec">{aiDelaySec > 0 ? `${aiDelaySec} giây` : 'ngay lập tức'}</strong>...
            </span>
          </div>
        )}

        {(error || toast) && (
          <div
            className={error ? 'error-banner' : 'info-banner'}
            style={{ margin: 0, padding: '6px 12px', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}
          >
            <span>{error || toast}</span>
            <button
              className="btn btn-ghost btn-sm"
              style={{ padding: '2px 8px' }}
              onClick={() => {
                setError(null);
                setToast(null);
              }}
            >
              ✕
            </button>
          </div>
        )}

        {/* ROW 2: OPPONENT FIELD (5 Ô PHÉP/BẪY + 3 Ô NGUYÊN TỐ/HỢP CHẤT) */}
        <div className="arena-field-row">
          <div className="side-pile">
            <div className="pile-card-box pile-deck">
              <div className="pile-inner" style={{ borderColor: '#5bddff', background: '#063252' }}>
                <img src="/assets/arena/emblem-atom-deck.svg" alt="" width={34} height={34} />
                <span style={{ fontSize: 10, fontWeight: 800 }}>TAY: {snapshot.opponent.handCount}</span>
              </div>
            </div>
            <span className="pile-label">BỘ BÀI · {snapshot.opponent.mainDeckCount}</span>
          </div>

          <div className="side-pile" onClick={() => setGraveModalOwner('opponent')}>
            <div className="pile-card-box pile-grave">
              <img src="/assets/arena/icon-grave.svg" alt="" width={30} height={30} />
              <span style={{ fontSize: 9, fontWeight: 700, color: '#cbd8ec' }}>
                {snapshot.opponent.graveyard.length} LÁ BỎ
              </span>
            </div>
            <span className="pile-label">MỘ · BÀI BỎ</span>
          </div>

          <div className="field-center-stack">
            {/* 5 Ô Bài Phép / Bẫy của đối thủ */}
            <div className="spell-trap-row-wrap">
              <div className="spell-trap-row">
                {snapshot.opponent.spellTrapSlots.map((slot) => {
                  const stCard = slot.card;
                  const canLitmus = Boolean(stCard && stCard.isFaceDown && targetingMode === 'litmus' && selectedHandId);
                  return (
                    <div
                      key={slot.slotIndex}
                      className={`st-slot ${stCard ? 'occupied' : ''} ${canLitmus ? 'targetable' : ''}`}
                      onClick={() => {
                        if (canLitmus && stCard && selectedHandId) {
                          void sendCommand(
                            { commandType: 'ActivateSpell', cardInstanceId: selectedHandId, targetCardInstanceId: stCard.instanceId },
                            'spellCast'
                          );
                        } else if (stCard && !stCard.isFaceDown) {
                          inspectByCode(stCard.cardCode);
                        }
                      }}
                      title={
                        stCard
                          ? stCard.isFaceDown
                            ? `Ô Phép/Bẫy #${slot.slotIndex + 1}: Bài bẫy đang úp`
                            : `${stCard.name} (${stCard.formula})`
                          : `Ô Phép/Bẫy #${slot.slotIndex + 1} (Trống)`
                      }
                    >
                      <span className="st-slot-idx">#{slot.slotIndex + 1}</span>
                      {stCard ? (
                        stCard.isFaceDown ? (
                          <>
                            <img src="/assets/arena/emblem-atom-purple.svg" alt="" width={20} height={20} />
                            <span className="st-slot-badge">BẪY ÚP</span>
                          </>
                        ) : (
                          <>
                            <span className="st-slot-badge">NGỬA</span>
                            <span className="st-slot-name">{stCard.name}</span>
                          </>
                        )
                      ) : (
                        <img src="/assets/arena/emblem-atom-purple.svg" alt="" width={20} height={20} style={{ opacity: 0.35 }} />
                      )}
                    </div>
                  );
                })}
              </div>
              <span className="st-zone-caption">
                KHU PHÉP / BẪY ĐỐI THỦ ({snapshot.opponent.spellTrapSlots.filter((s) => s.card).length}/5 Ô)
              </span>
            </div>

            {/* 3 Ô Nguyên tố / Hợp chất của đối thủ (lá thế Thủ để úp giấu thông tin) */}
            <div className="monster-slots-group">
              {snapshot.opponent.monsterSlots.map((slot) => {
                const card = slot.card;
                const isHiddenOpp = Boolean(card && card.isFaceDown && card.cardCode === 'HIDDEN');
                const isTargetable =
                  Boolean(card) &&
                  ((targetingMode === 'attack' && !(selectedFieldCard?.sourceCardId === 4 && !isHiddenOpp && card?.sourceCardId === 26)) ||
                    (targetingMode === 'acidSpell' && Boolean(card && !isHiddenOpp && ['Mg', 'Al', 'Zn', 'Fe'].includes(card.formula))));
                return (
                  <div key={slot.slotIndex} className="monster-slot">
                    <div className="monster-slot-corner" />
                    {card ? (
                      <FieldMonsterCard
                        card={card}
                        selected={false}
                        targetable={isTargetable}
                        onClick={() => void handleOpponentCardClick(card)}
                        onInspect={isHiddenOpp ? undefined : () => inspectByCode(card.cardCode)}
                      />
                    ) : (
                      <img className="slot-emblem" src="/assets/arena/emblem-atom-slot.svg" alt="" />
                    )}
                  </div>
                );
              })}
            </div>
          </div>

          <div className="side-pile">
            <div className="pile-card-box pile-purple">
              <div className="pile-inner" style={{ borderColor: '#c78dff', background: '#231b55' }}>
                <img src="/assets/arena/emblem-atom-purple.svg" alt="" width={32} height={32} />
                <span style={{ fontFamily: 'var(--font-mono)', fontWeight: 800, fontSize: 14 }}>
                  {snapshot.opponent.extraDeckCount}
                </span>
              </div>
            </div>
            <span className="pile-label">EXTRA · {snapshot.opponent.extraDeckCount}</span>
          </div>
        </div>

        {/* ROW 3: CENTER DIVIDER */}
        <div className="arena-divider">
          <span className="divider-arrows">❯❯❯</span>
          <span className="divider-title">
            KHU VỰC ĐẤU · PHA {formatPhaseVi(snapshot.currentPhase)}
            {snapshot.status === 'Paused' && ' · ⏸ TẠM DỪNG'}
            {snapshot.viewer.heatingActiveThisTurn && ' · 🔥 ĐUN NÓNG ĐANG BẬT'}
          </span>
          <span className="divider-arrows">❮❮❮</span>
        </div>

        {/* ROW 4: PLAYER FIELD (3 Ô NGUYÊN TỐ/HỢP CHẤT + 5 Ô PHÉP/BẪY) */}
        <div className="arena-field-row">
          <div className="side-pile">
            <div className="pile-card-box pile-deck">
              <div className="pile-inner" style={{ borderColor: '#5bddff', background: '#063252' }}>
                <img src="/assets/arena/emblem-atom-deck.svg" alt="" width={36} height={36} />
              </div>
            </div>
            <span className="pile-label">BỘ BÀI · {snapshot.viewer.mainDeckCount}</span>
          </div>

          <div className="side-pile" onClick={() => setGraveModalOwner('viewer')}>
            <div className="pile-card-box pile-grave">
              <img src="/assets/arena/icon-grave.svg" alt="" width={30} height={30} />
              <span style={{ fontSize: 9, fontWeight: 700, color: '#cbd8ec' }}>
                {snapshot.viewer.graveyard.length} LÁ BỎ
              </span>
            </div>
            <span className="pile-label">MỘ · BÀI BỎ</span>
          </div>

          <div className="field-center-stack">
            {/* 3 Ô Nguyên tố / Hợp chất của bạn */}
            <div className="monster-slots-group">
              {snapshot.viewer.monsterSlots.map((slot) => {
                const card = slot.card;
                const canDropHere = !card && isMyTurn && selectedHandCard?.category === 'Element' && !snapshot.viewer.elementPlayedThisTurn;
                return (
                  <div
                    key={slot.slotIndex}
                    className={`monster-slot ${canDropHere ? 'can-place' : ''}`}
                    onClick={() => {
                      if (canDropHere) void handlePlaySelectedHand(slot.slotIndex);
                    }}
                  >
                    <div className="monster-slot-corner" />
                    {card ? (
                      <FieldMonsterCard
                        card={card}
                        selected={selectedFieldId === card.instanceId}
                        targetable={targetingMode === 'electrolysis' || targetingMode === 'allyBoost'}
                        onClick={() => void handleOwnFieldCardClick(card)}
                        onInspect={() => inspectByCode(card.cardCode)}
                      />
                    ) : (
                      <img className="slot-emblem" src="/assets/arena/emblem-atom-slot.svg" alt="" />
                    )}
                  </div>
                );
              })}
            </div>

            {/* 5 Ô Đặt Bài Phép / Bẫy của bạn */}
            <div className="spell-trap-row-wrap">
              <div className="spell-trap-row">
                {snapshot.viewer.spellTrapSlots.map((slot) => {
                  const stCard = slot.card;
                  const canPlaceTrapHere =
                    !stCard &&
                    isMyTurn &&
                    snapshot.currentPhase === 'Action' &&
                    selectedHandCard?.category === 'Trap' &&
                    !snapshot.viewer.spellOrTrapPlayedThisTurn;
                  return (
                    <div
                      key={slot.slotIndex}
                      className={`st-slot ${stCard ? 'occupied' : ''} ${canPlaceTrapHere ? 'can-place' : ''}`}
                      onClick={() => {
                        if (canPlaceTrapHere) {
                          void handlePlaySelectedHand(slot.slotIndex);
                        } else if (stCard) {
                          inspectByCode(stCard.cardCode);
                        }
                      }}
                      title={
                        stCard
                          ? `${stCard.name} (${stCard.isFaceDown ? 'Đang úp' : 'Đang ngửa'}) — Nhấn để xem chi tiết`
                          : canPlaceTrapHere
                          ? `Nhấn để úp lá bẫy vào ô Phép/Bẫy #${slot.slotIndex + 1}`
                          : `Ô Bài Phép / Bẫy #${slot.slotIndex + 1} (Trống)`
                      }
                    >
                      <span className="st-slot-idx">#{slot.slotIndex + 1}</span>
                      {stCard ? (
                        <>
                          <span className="st-slot-badge">{stCard.isFaceDown ? '🔒 ÚP' : 'NGỬA'}</span>
                          <span className="st-slot-name">{stCard.name}</span>
                        </>
                      ) : (
                        <img src="/assets/arena/emblem-atom-purple.svg" alt="" width={20} height={20} style={{ opacity: 0.35 }} />
                      )}
                    </div>
                  );
                })}
              </div>
              <span className="st-zone-caption">
                5 Ô ĐẶT BÀI PHÉP / BẪY CỦA BẠN ({snapshot.viewer.spellTrapSlots.filter((s) => s.card).length}/5)
              </span>
            </div>
          </div>

          <div className="side-pile" onClick={() => setShowSynthesis(true)}>
            <div className="pile-card-box pile-purple">
              <div className="pile-inner" style={{ borderColor: '#c78dff', background: '#231b55' }}>
                <img src="/assets/arena/emblem-atom-purple.svg" alt="" width={32} height={32} />
                <span style={{ fontFamily: 'var(--font-mono)', fontWeight: 800, fontSize: 14, color: '#d8b4fe' }}>
                  {snapshot.viewer.extraDeckCount}
                </span>
              </div>
            </div>
            <span className="pile-label">EXTRA · {snapshot.viewer.extraDeckCount}</span>
          </div>
        </div>

        {/* Contextual Bar when selecting Hand / Field card */}
        {(selectedHandCard || selectedFieldCard || targetingMode !== 'none') && (
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              gap: 10,
              flexWrap: 'wrap',
              padding: '6px 12px',
              borderRadius: 8,
              background: 'rgba(7, 21, 46, 0.92)',
              border: '1px solid var(--cat-element)',
              fontSize: 12,
            }}
          >
            {selectedHandCard && (
              <>
                <strong>
                  Đang chọn trên tay: {selectedHandCard.name} ({selectedHandCard.formula})
                </strong>
                {selectedHandCard.category === 'Element' && (
                  <>
                    <button
                      className={`btn btn-sm ${playPosition === 'Attack' ? 'btn-danger' : 'btn-ghost'}`}
                      onClick={() => setPlayPosition('Attack')}
                    >
                      Thế Công
                    </button>
                    <button
                      className={`btn btn-sm ${playPosition === 'Defense' ? 'btn-primary' : 'btn-ghost'}`}
                      onClick={() => setPlayPosition('Defense')}
                    >
                      🛡️ Thế Thủ (Úp bài)
                    </button>
                  </>
                )}
                <button className="btn btn-ghost btn-sm" onClick={() => inspectByCode(selectedHandCard.cardCode)}>
                  🔍 Xem kiến thức THCS
                </button>
              </>
            )}

            {selectedFieldCard && (
              <>
                <strong>
                  Trên sân: {selectedFieldCard.name} (ATK {selectedFieldCard.effectiveAtk} / DEF {selectedFieldCard.effectiveDef})
                </strong>
                {isMyTurn && snapshot.currentPhase === 'Action' && !selectedFieldCard.hasChangedPositionThisTurn && !selectedFieldCard.hasAttackedThisTurn && (
                  <button
                    className="btn btn-primary btn-sm"
                    disabled={busy}
                    onClick={() =>
                      void sendCommand({ commandType: 'ChangePosition', cardInstanceId: selectedFieldCard.instanceId }, 'positionChange')
                    }
                  >
                    🔄 Đổi sang thế {selectedFieldCard.position === 'Attack' ? 'Thủ' : 'Công'}
                  </button>
                )}
                {canActivateSelectedFieldEffect && (
                  <button
                    className="btn btn-purple btn-sm"
                    disabled={busy}
                    onClick={() => {
                      if (selectedFieldCard.sourceCardId === 2) {
                        audioService.playSfx('cardSelect');
                        setTargetingMode('allyBoost');
                        setToast('Chọn 1 lá Nguyên tố thế Công của bạn để Oxi tăng +200 ATK.');
                      } else {
                        void sendCommand(
                          { commandType: 'ActivateCardEffect', cardInstanceId: selectedFieldCard.instanceId },
                          'spellCast'
                        );
                      }
                    }}
                  >
                    ✨ Kích hoạt hiệu ứng {selectedFieldCard.formula}
                  </button>
                )}
                <button className="btn btn-ghost btn-sm" onClick={() => inspectByCode(selectedFieldCard.cardCode)}>
                  🔍 Xem chi tiết
                </button>
              </>
            )}

            {targetingMode !== 'none' && (
              <button className="btn btn-ghost btn-sm" onClick={() => setTargetingMode('none')}>
                Hủy chọn mục tiêu
              </button>
            )}
          </div>
        )}

        {/* ROW 5: BOTTOM HAND & TACTICAL ACTION PAD (Figma 4:8) */}
        <div className="arena-bottom-zone">
          {/* Player HUD */}
          <div
            className={`hud-player-box ${isMyTurn ? 'active-turn' : ''} ${
              myLpFx ? (myLpFx.delta < 0 ? 'lp-hit' : 'lp-heal') : ''
            } ${snapshot.viewer.lifePoints > 0 && snapshot.viewer.lifePoints <= 1000 ? 'low-lp-danger' : ''}`}
          >
            {myLpFx && (
              <span key={myLpFx.key} className={`lp-delta-popup ${myLpFx.delta < 0 ? 'damage' : 'heal'}`}>
                {myLpFx.delta > 0 ? `+${myLpFx.delta.toLocaleString('vi-VN')}` : myLpFx.delta.toLocaleString('vi-VN')} LP
              </span>
            )}
            <img
              className="hud-avatar"
              src={`/assets/arena/${snapshot.viewer.avatarKey || 'avatar-player'}.png`}
              alt={snapshot.viewer.displayName}
            />
            <div className="hud-info">
              <div className="hud-name-row">
                <span className="hud-name">{snapshot.viewer.displayName}</span>
                <span style={{ fontSize: 10, color: '#36f28e' }}>BẠN</span>
              </div>
              <div className="hud-rank-row">
                <span className="hud-rank">
                  <img src="/assets/arena/icon-star.svg" alt="" width={13} height={13} />
                  {snapshot.viewer.rankTier}
                </span>
                <span className="hud-lp-text">
                  {displayMyLp.toLocaleString('vi-VN')} / {snapshot.viewer.maxLifePoints.toLocaleString('vi-VN')} LP
                </span>
              </div>
              <div className="lp-track">
                <div className="lp-fill" style={{ width: `${myLpPct}%` }} />
              </div>
            </div>
          </div>

          {/* Hand Cards Fan + Dedicated 5-Use Challenge Card (pinned outside scroll strip) */}
          <div className="hand-zone">
            <div className="hand-tray-row">
              {/* Lá Thử Thách Hóa Học cố định (mặc định mỗi người luôn có sẵn, dùng tối đa 5 lần/trận) */}
              {snapshot.viewer.dedicatedChallengeCard && (
                <button
                  type="button"
                  className={`dedicated-challenge-card ${
                    isMyTurn &&
                    snapshot.currentPhase === 'Action' &&
                    snapshot.viewer.challengesRemaining > 0 &&
                    snapshot.viewer.challengesUsedThisTurn === 0
                      ? 'ready'
                      : 'spent'
                  }`}
                  disabled={
                    busy ||
                    !isMyTurn ||
                    snapshot.currentPhase !== 'Action' ||
                    snapshot.viewer.challengesRemaining <= 0 ||
                    snapshot.viewer.challengesUsedThisTurn > 0
                  }
                  onMouseEnter={() => audioService.playSfx('cardHover')}
                  onClick={() =>
                    void sendCommand(
                      {
                        commandType: 'ActivateChallenge',
                        cardInstanceId: snapshot.viewer.dedicatedChallengeCard!.instanceId,
                      },
                      'challengeOpen'
                    )
                  }
                  title="Lá Thử Thách Hóa Học cố định: bấm để mở ngẫu nhiên 1/52 câu hỏi THCS (20s, đúng +300 LP)"
                >
                  <span className="dcc-uses-pill">
                    {snapshot.viewer.challengesRemaining}/{snapshot.viewer.maxChallengesPerMatch} LẦN
                  </span>
                  <div className="dcc-name">Thử Thách</div>
                  <div className="dcc-art">
                    <img
                      src={snapshot.viewer.dedicatedChallengeCard.artworkPath || '/assets/cards/HC22-037.jpg'}
                      alt="Thử Thách Hóa Học"
                    />
                    <span className="dcc-symbol">52 CÂU</span>
                  </div>
                  <div className="dcc-stats">+300 LP · 20s</div>
                </button>
              )}

              <div className="hand-fan">
                {snapshot.viewer.hand.map((card) => (
                  <HandMiniCard
                    key={card.instanceId}
                    card={card}
                    selected={selectedHandId === card.instanceId}
                    onClick={() => {
                      setSelectedFieldId(null);
                      setTargetingMode('none');
                      setSelectedHandId((prev) => (prev === card.instanceId ? null : card.instanceId));
                    }}
                    onInspect={() => inspectByCode(card.cardCode)}
                  />
                ))}
              </div>
            </div>
            <div className="hand-caption">
              BÀI TRÊN TAY ({snapshot.viewer.handCount}) · THỬ THÁCH CÒN {snapshot.viewer.challengesRemaining}/
              {snapshot.viewer.maxChallengesPerMatch} LẦN
            </div>
          </div>

          {/* 2x2 Tactical Pad (Figma 4:251..4:283) */}
          <div className="tactical-pad-wrap">
            <div className="tactical-grid">
              <button
                className="tactical-btn play"
                disabled={busy || !isMyTurn || !selectedHandCard || snapshot.currentPhase !== 'Action'}
                onClick={() => void handlePlaySelectedHand()}
              >
                <img src="/assets/arena/icon-play.svg" alt="" />
                <span>ĐẶT BÀI</span>
              </button>

              <button
                className="tactical-btn synth"
                disabled={busy || !isMyTurn || snapshot.currentPhase !== 'Action'}
                onClick={() => setShowSynthesis(true)}
              >
                <img src="/assets/arena/icon-synth.svg" alt="" />
                <span>TỔNG HỢP</span>
              </button>

              <button
                className="tactical-btn attack"
                disabled={
                  busy ||
                  !isMyTurn ||
                  snapshot.turnNumber < 2 ||
                  snapshot.currentPhase === 'ChallengePending' ||
                  snapshot.viewer.attacksUsedThisTurn >= 1
                }
                onClick={() => void handleAttackButton()}
                title={snapshot.viewer.attacksUsedThisTurn >= 1 ? 'Bạn đã tấn công 1/1 lần trong lượt này' : 'Tấn công (tối đa 1 lần / lượt)'}
              >
                <img src="/assets/arena/icon-attack.svg" alt="" />
                <span>TẤN CÔNG ({snapshot.viewer.attacksUsedThisTurn}/1)</span>
              </button>

              <button
                className="tactical-btn endturn"
                disabled={busy || !isMyTurn || snapshot.currentPhase === 'ChallengePending'}
                onClick={() => void sendCommand({ commandType: 'EndTurn' }, 'click')}
              >
                <img src="/assets/arena/icon-endturn.svg" alt="" />
                <span>KẾT THÚC LƯỢT</span>
              </button>
            </div>

            <div className="tactical-limit-line">
              Nguyên tố: {snapshot.viewer.elementPlayedThisTurn ? '1/1' : '0/1'} · Tấn công:{' '}
              {snapshot.viewer.attacksUsedThisTurn}/1 · Phép/Bẫy: {snapshot.viewer.spellOrTrapPlayedThisTurn ? '1/1' : '0/1'}
            </div>

            <div className="tactical-tools-row">
              <button className="btn btn-ghost btn-sm" style={{ flex: 1 }} onClick={() => setShowLogDrawer(true)}>
                📜 Nhật ký ({snapshot.recentLogs.length})
              </button>
              <button className="btn btn-ghost btn-sm" onClick={() => setShowGuideModal(true)} title="Xem nhanh luật chơi & ví dụ">
                📖 Luật
              </button>
              <button className="btn btn-ghost btn-sm" style={{ flex: 1 }} onClick={() => setShowSettings(true)}>
                💾 Lưu / Pause
              </button>
              <button className="btn btn-ghost btn-sm" onClick={() => navigate('/dau-tri-the-bai-hoa-hoc')}>
                🏠
              </button>
            </div>
          </div>
        </div>
      </div>

      {/* ROW 6: FOOTER TURN BAR (Figma 4:9) */}
      <footer className="arena-footer-bar">
        <span className="footer-safety">! Mô phỏng học tập — Không tự thực hiện thí nghiệm hóa học.</span>
        <span className="footer-turn">
          LƯỢT {String(snapshot.turnNumber).padStart(2, '0')} ·{' '}
          {snapshot.status === 'Paused'
            ? '⏸ ĐANG TẠM DỪNG'
            : snapshot.status === 'Finished'
            ? 'TRẬN ĐẤU ĐÃ KẾT THÚC'
            : isViewerActiveTurn
            ? 'LƯỢT CỦA BẠN'
            : `LƯỢT ${snapshot.opponent.displayName.toUpperCase()}`}
        </span>
        <span className="footer-timer">
          <span style={{ color: '#b6d6ef', fontWeight: 700 }}>THỜI GIAN LƯỢT</span>
          <img src="/assets/arena/icon-clock.svg" alt="" width={18} height={18} />
          <span className={`footer-timer-val ${turnSec <= 10 ? 'urgent' : ''}`}>{turnSec} GIÂY</span>
        </span>
      </footer>

      {/* CINEMATIC ATTACK CLASH OVERLAY (2 lá thẻ + số LP bị trừ + SFX) */}
      <CombatClashOverlay clash={activeClash} onClose={() => setActiveClash(null)} />

      {/* MODALS */}
      {showSynthesis && (
        <SynthesisModal
          snapshot={snapshot}
          busy={busy}
          onClose={() => setShowSynthesis(false)}
          onConfirm={async (payload) => {
            await sendCommand(
              {
                commandType: 'SynthesizeCompound',
                recipeCardCode: payload.recipeCardCode,
                materialInstanceIds: payload.materialInstanceIds,
                balanceCardInstanceId: payload.balanceCardInstanceId,
                preferredPosition: payload.preferredPosition,
              },
              'synthesize'
            );
            setShowSynthesis(false);
          }}
        />
      )}

      <ChallengeQuestionModal
        prompt={snapshot.activeChallenge}
        outcome={snapshot.activeChallenge ? null : visibleOutcome}
        busy={busy}
        onSubmitAnswer={async (displayKey) => {
          await sendCommand({ commandType: 'AnswerChallenge', selectedOptionKey: displayKey });
        }}
        onDismissOutcome={() => {
          if (snapshot.lastChallengeOutcome) {
            setDismissedOutcomeKey(
              `${snapshot.matchId}_${snapshot.lastChallengeOutcome.questionCode}_${snapshot.viewer.challengesUsedThisMatch}`
            );
          }
        }}
      />

      <CardDetailModal card={inspectCard} onClose={() => setInspectCard(null)} />

      <SettingsPauseModal
        open={showSettings}
        inMatch
        canPauseClock={snapshot.canPauseClock}
        isPaused={snapshot.status === 'Paused'}
        onTogglePause={async (paused) => {
          const updated = await api.setPause(snapshot.matchId, paused);
          applySnapshot(updated);
        }}
        onSaveMatch={async (name) => {
          await api.saveMatch(snapshot.matchId, name);
          setToast(`Đã lưu trận đấu "${name}" thành công!`);
        }}
        onSurrender={async () => {
          await sendCommand({ commandType: 'Surrender' }, 'defeat');
        }}
        onClose={() => setShowSettings(false)}
      />

      {/* Quick How-to-Play Guide Modal */}
      {showGuideModal && (
        <div className="modal-backdrop" onClick={() => setShowGuideModal(false)}>
          <div className="modal-box" style={{ maxWidth: 680 }} onClick={(e) => e.stopPropagation()}>
            <div className="modal-header">
              <h3 className="section-title" style={{ color: 'var(--cat-element)' }}>
                📖 HƯỚNG DẪN CÁCH CHƠI NHANH & VÍ DỤ
              </h3>
              <button className="btn btn-ghost btn-sm" onClick={() => setShowGuideModal(false)}>
                ✕ Đóng
              </button>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10, fontSize: 13, lineHeight: 1.6 }}>
              <div className="lab-panel" style={{ padding: 12 }}>
                <strong>1. Bộ bài 93 loại thẻ:</strong> 41 lá Main Deck + 66 lá Extra Deck + <strong>1 lá Thử Thách cố định dùng 5 lần/trận</strong>.
                <br />
                <strong>2. Luật lượt đấu:</strong> 3 ô Nguyên tố/Hợp chất + <strong>5 ô Phép/Bẫy</strong>; đặt tối đa 1 Nguyên tố/lượt (Thế Thủ tự úp bài giấu đối phương); <strong>tấn công tối đa 1 lần/lượt</strong> từ Lượt 2 (hiện banner 4 giây).
              </div>
              <div className="lab-panel" style={{ padding: 12 }}>
                <strong>Ví dụ Tổng hợp:</strong> Có <code>H + O</code> → mở <strong>TỔNG HỢP</strong> (chỉ hiện các chất tạo được) → ghép ngay <strong>H₂O (900/1200)</strong> không cần CB-∞. Nếu ghép <code>Fe₂O₃</code> hoặc <code>CaCO₃</code> (phức tạp) → chọn thêm 1 lá <code>CB-∞</code>.
              </div>
              <div className="lab-panel" style={{ padding: 12 }}>
                <strong>Ví dụ Phòng thủ úp & Thử Thách:</strong> Úp <code>Cu (DEF 900)</code> ở thế Thủ → đối thủ lấy <code>Na (ATK 800)</code> đánh vào sẽ lật <code>Cu</code> và bị phản <strong>−100 LP</strong>. Bấm thẻ <strong>Thử Thách (5/5)</strong> mở 1/52 câu hỏi, đúng trong 20s nhận <strong>+300 LP</strong>!
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Graveyard Modal */}
      {graveModalOwner && (
        <div className="modal-backdrop" onClick={() => setGraveModalOwner(null)}>
          <div className="modal-box" onClick={(e) => e.stopPropagation()}>
            <div className="modal-header">
              <h3 className="section-title">
                🪦 Mộ bài của {graveModalOwner === 'viewer' ? snapshot.viewer.displayName : snapshot.opponent.displayName}
              </h3>
              <button className="btn btn-ghost btn-sm" onClick={() => setGraveModalOwner(null)}>
                ✕ Đóng
              </button>
            </div>
            {(graveModalOwner === 'viewer' ? snapshot.viewer.graveyard : snapshot.opponent.graveyard).length === 0 ? (
              <p className="muted-text">Chưa có lá bài nào trong Mộ.</p>
            ) : (
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 10 }}>
                {(graveModalOwner === 'viewer' ? snapshot.viewer.graveyard : snapshot.opponent.graveyard).map((c) => (
                  <HandMiniCard
                    key={c.instanceId}
                    card={c}
                    selected={false}
                    onClick={() => inspectByCode(c.cardCode)}
                  />
                ))}
              </div>
            )}
          </div>
        </div>
      )}

      {/* Action Log Drawer */}
      {showLogDrawer && (
        <div className="modal-backdrop" onClick={() => setShowLogDrawer(false)}>
          <div className="modal-box" onClick={(e) => e.stopPropagation()}>
            <div className="modal-header">
              <h3 className="section-title">📜 NHẬT KÝ TRẬN ĐẤU (ACTION LOG)</h3>
              <button className="btn btn-ghost btn-sm" onClick={() => setShowLogDrawer(false)}>
                ✕ Đóng
              </button>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6, maxHeight: 420, overflowY: 'auto' }}>
              {snapshot.recentLogs.map((l) => (
                <div key={l.sequenceNumber} style={{ fontSize: 13, padding: '7px 10px', borderRadius: 6, background: 'var(--bg-card-formula)' }}>
                  <strong style={{ color: 'var(--hud-turn-gold)' }}>[Lượt {l.turnNumber}]</strong> {l.summaryVi}
                </div>
              ))}
            </div>
          </div>
        </div>
      )}

      {/* Match Result Modal (Clean Rematch / Replay) */}
      {snapshot.status === 'Finished' && (
        <div className="modal-backdrop">
          <div className="modal-box" style={{ maxWidth: 540, textAlign: 'center', borderColor: 'var(--hud-rank-gold)' }}>
            <h2
              className="section-title"
              style={{
                fontSize: 28,
                color:
                  snapshot.winnerPlayerId === snapshot.viewer.playerId
                    ? 'var(--cat-spell)'
                    : snapshot.winnerPlayerId === null
                    ? 'var(--hud-turn-gold)'
                    : '#ff8c88',
              }}
            >
              {snapshot.winnerPlayerId === snapshot.viewer.playerId
                ? '🏆 CHIẾN THẮNG!'
                : snapshot.winnerPlayerId === null
                ? '🤝 HÒA!'
                : '💔 THẤT BẠI'}
            </h2>
            <p className="muted-text" style={{ marginTop: 8, fontSize: 14 }}>
              {snapshot.endReasonVi || snapshot.endReason}
            </p>

            <div className="stat-grid" style={{ gridTemplateColumns: '1fr 1fr', margin: '18px 0' }}>
              <div className="stat-tile">
                <div className="stat-value" style={{ color: 'var(--cat-spell)' }}>
                  {snapshot.viewer.lifePoints}
                </div>
                <div className="stat-label">{snapshot.viewer.displayName} (LP)</div>
              </div>
              <div className="stat-tile">
                <div className="stat-value" style={{ color: '#ff8c88' }}>
                  {snapshot.opponent.lifePoints}
                </div>
                <div className="stat-label">{snapshot.opponent.displayName} (LP)</div>
              </div>
            </div>

            <div style={{ display: 'flex', justifyContent: 'center', gap: 10, flexWrap: 'wrap' }}>
              <button className="btn btn-primary" disabled={busy} onClick={() => void handleRematch()}>
                🔁 Đấu lại sạch (Rematch)
              </button>
              <button className="btn btn-ghost" onClick={() => setShowLogDrawer(true)}>
                📜 Xem nhật ký
              </button>
              <button className="btn btn-ghost" onClick={() => navigate('/dau-tri-the-bai-hoa-hoc')}>
                🏠 Về trang chủ
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

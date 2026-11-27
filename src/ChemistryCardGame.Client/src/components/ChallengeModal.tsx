import { useEffect, useState } from 'react';
import { ModalDialog } from './ModalDialog';
import type { ActiveChallengeView } from '../types/game';

interface ChallengeModalProps {
  challenge: ActiveChallengeView | null | undefined;
  selfPlayerId: string;
  submitting: boolean;
  onSubmitAnswer: (optionIndex: number) => void;
}

export function ChallengeModal({ challenge, selfPlayerId, submitting, onSubmitAnswer }: ChallengeModalProps) {
  const [secondsLeft, setSecondsLeft] = useState(20);

  useEffect(() => {
    if (!challenge) return;
    const tick = () => {
      const ms = new Date(challenge.expiresAtUtc).getTime() - Date.now();
      setSecondsLeft(Math.max(0, Math.ceil(ms / 1000)));
    };
    tick();
    const id = window.setInterval(tick, 250);
    return () => window.clearInterval(id);
  }, [challenge]);

  if (!challenge || challenge.isAnswered || challenge.ownerPlayerId !== selfPlayerId) {
    return null;
  }

  const letters = ['A', 'B', 'C', 'D'];

  return (
    <ModalDialog open={true} title={`THỬ THÁCH HÓA HỌC · ${challenge.cardName}`} closeDisabled>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <span style={{ color: '#facc15', fontWeight: 800 }}>Đúng: +300 LP (tối đa 5.000 LP) · Sai/Hết giờ: +0 LP</span>
          <span
            className={secondsLeft <= 5 ? 'timer-urgent' : ''}
            style={{
              padding: '4px 12px',
              borderRadius: 999,
              border: '1px solid #facc15',
              fontWeight: 900,
              fontSize: '1rem',
            }}
          >
            ⏱ {secondsLeft}s
          </span>
        </div>

        <div className="lab-panel" style={{ padding: 14, fontSize: '1.04rem', fontWeight: 700, lineHeight: 1.45 }}>
          {challenge.prompt}
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10 }}>
          {challenge.shuffledOptions.map((opt, idx) => (
            <button
              key={idx}
              type="button"
              className="btn btn-ghost"
              disabled={submitting || secondsLeft <= 0}
              style={{ justifyContent: 'flex-start', textAlign: 'left', padding: '12px 14px' }}
              onClick={() => onSubmitAnswer(idx)}
            >
              <strong style={{ color: '#48c8fa' }}>{letters[idx]}.</strong>
              <span>{opt}</span>
            </button>
          ))}
        </div>

        <div style={{ fontSize: '0.8rem', color: '#93b4d8' }}>
          Chỉ được khóa 1 đáp án; server xáo thứ tự lựa chọn và chấm điểm trực tiếp.
        </div>
      </div>
    </ModalDialog>
  );
}

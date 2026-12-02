import type { CardDefinitionDto } from '../types/api';
import { ChemCardFull } from './ChemCard';

export function CardDetailModal({
  card,
  onClose,
}: {
  card: CardDefinitionDto | null;
  onClose: () => void;
}) {
  if (!card) return null;

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div className="modal-box" style={{ maxWidth: 860 }} onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <div>
            <h3 className="section-title">
              {card.name} ({card.formula})
            </h3>
            <p className="muted-text">
              Mã thẻ chuẩn: {card.cardCode} · Chủ đề: {card.topic} ·{' '}
              {card.isInStandardDeck ? `Có trong Bộ chuẩn 1v1 (×${card.standardQuantity})` : 'Thẻ dự phòng / mở rộng'}
            </p>
          </div>
          <button className="btn btn-ghost btn-sm" onClick={onClose}>
            ✕ Đóng
          </button>
        </div>

        <div style={{ display: 'flex', gap: 24, flexWrap: 'wrap', alignItems: 'flex-start' }}>
          <ChemCardFull card={card} modalSize />

          <div style={{ flex: 1, minWidth: 260, display: 'flex', flexDirection: 'column', gap: 14 }}>
            <div className="lab-panel" style={{ padding: 14 }}>
              <div className="form-label" style={{ color: 'var(--cat-element)', marginBottom: 6 }}>
                1. Hiệu ứng · Quy ước trong Game (V2.2)
              </div>
              <p style={{ margin: 0, fontSize: 14, lineHeight: 1.55 }}>
                {card.effectText || 'Lá bài cơ bản không có hiệu ứng đặc biệt.'}
              </p>
            </div>

            <div className="lab-panel" style={{ padding: 14, borderColor: 'rgba(107, 241, 166, 0.45)' }}>
              <div className="form-label" style={{ color: 'var(--cat-spell)', marginBottom: 6 }}>
                2. Kiến thức Hóa học THCS
              </div>
              <p style={{ margin: 0, fontSize: 14, lineHeight: 1.55 }}>{card.knowledgeText}</p>
            </div>

            {card.synthesis && (
              <div className="lab-panel" style={{ padding: 14, borderColor: 'rgba(188, 146, 255, 0.45)' }}>
                <div className="form-label" style={{ color: 'var(--cat-compound)', marginBottom: 6 }}>
                  3. Quy tắc Tổng hợp (Extra Deck)
                </div>
                <p style={{ margin: 0, fontSize: 13, lineHeight: 1.5 }}>
                  • Phân loại:{' '}
                  <strong>{card.synthesis.isComplex ? 'Hợp chất phức tạp' : 'Hợp chất đơn giản'}</strong>
                  <br />• Nguyên tố bắt buộc (1 lá/loại):{' '}
                  <strong>{card.synthesis.requiredElements.join(' + ')}</strong>
                  <br />• Lá Cân Bằng nguyên tử (CB-∞):{' '}
                  <strong>{card.synthesis.requiresBalanceCard ? 'Bắt buộc +1 lá' : 'Không sử dụng'}</strong>
                  {card.synthesis.requiresHeating && (
                    <>
                      <br />• Điều kiện bổ sung: <strong>Đã kích hoạt Đun nóng (t°) trong lượt</strong>
                    </>
                  )}
                </p>
              </div>
            )}

            <div className="safety-banner">
              ⚠ {card.safetyNote || 'Mô phỏng học tập — ATK/DEF là chỉ số trò chơi; tuyệt đối không tự thực hiện thí nghiệm hóa học.'}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

import { useNavigate } from 'react-router-dom';
import { audioService } from '../services/audioService';

export function HowToPlayPage() {
  const navigate = useNavigate();

  const go = (path: string) => {
    audioService.playSfx('click');
    navigate(path);
  };

  return (
    <div className="page-shell">
      <div className="lab-panel" style={{ marginBottom: 18 }}>
        <div className="lab-panel-header">
          <div>
            <span className="brand-badge">LUẬT CHƠI CHÍNH THỨC · 93 LOẠI THẺ</span>
            <h1 className="section-title" style={{ fontSize: 26, marginTop: 8 }}>
              📖 HƯỚNG DẪN CÁCH CHƠI & VÍ DỤ CỤ THỂ
            </h1>
            <p className="muted-text" style={{ marginTop: 6, fontSize: 14 }}>
              Toàn bộ quy tắc thi đấu 1v1 Đấu Trí Thẻ Bài Hóa Học THCS (41 lá Main Deck + 66 lá Extra Deck + 1 lá Thử
              Thách cố định dùng 5 lần = đủ 93/93 loại thẻ) kèm các tình huống minh họa trực quan.
            </p>
          </div>
          <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
            <button className="btn btn-primary" onClick={() => go('/dau-tri-the-bai-hoa-hoc/luyen-ai')}>
              🤖 Tập đấu với AI ngay
            </button>
            <button className="btn btn-ghost" onClick={() => go('/dau-tri-the-bai-hoa-hoc/bo-bai')}>
              🃏 Xem đủ 93 thẻ bài
            </button>
          </div>
        </div>

        {/* 1. MỤC TIÊU & BỘ BÀI */}
        <div className="stat-grid" style={{ marginTop: 14 }}>
          <div className="stat-tile">
            <div className="stat-value" style={{ color: 'var(--cat-spell)' }}>
              4.000 LP
            </div>
            <div className="stat-label">Điểm gốc đầu trận (Tối đa 5.000)</div>
          </div>
          <div className="stat-tile">
            <div className="stat-value" style={{ color: 'var(--cat-element)' }}>
              41 Main
            </div>
            <div className="stat-label">16 Nguyên tố · 5 Phép · 4 Bẫy · 3 CB-∞</div>
          </div>
          <div className="stat-tile">
            <div className="stat-value" style={{ color: 'var(--cat-compound)' }}>
              66 Extra
            </div>
            <div className="stat-label">Đủ 66 Hợp chất (tạo từ Nguyên tố)</div>
          </div>
          <div className="stat-tile">
            <div className="stat-value" style={{ color: 'var(--hud-rank-gold)' }}>
              5 Lần
            </div>
            <div className="stat-label">1 lá Thử Thách cố định (52 câu hỏi)</div>
          </div>
        </div>
      </div>

      {/* 2. CẤU TRÚC SÂN ĐẤU & LUẬT LƯỢT CHƠI */}
      <div className="two-col-grid" style={{ marginBottom: 18 }}>
        <div className="lab-panel">
          <h2 className="section-title" style={{ color: 'var(--cat-element)', marginBottom: 12 }}>
            1. Cấu trúc Bàn đấu & Điều kiện Thắng
          </h2>
          <ul style={{ margin: 0, paddingLeft: 18, lineHeight: 1.75, fontSize: 13.5, color: '#dceeff' }}>
            <li>
              <strong>3 ô Nguyên tố / Hợp chất:</strong> Đặt thẻ chiến đấu ở <strong>Thế Công</strong> (đặt ngửa, hiện
              ATK/DEF) hoặc <strong>Thế Thủ</strong> (<strong>đặt úp giấu hoàn toàn thông tin</strong> khỏi đối phương
              cho đến khi bị tấn công hoặc lật sang Thế Công).
            </li>
            <li>
              <strong>5 ô Đặt Bài Phép / Bẫy:</strong> Úp tối đa 5 lá Bài Bẫy (`Trung hòa`, `Ngăn gỉ`, `Kết tủa`, `Bảo
              toàn nguyên tử`) để tự kích hoạt phản đòn khi đối thủ ra bài tương ứng.
            </li>
            <li>
              <strong>1 lá Thử Thách Hóa Học cố định:</strong> Mặc định mỗi người chơi luôn có sẵn ngay trên bàn đấu và
              được bấm dùng tối đa <strong>5 lần / trận</strong> (tối đa 1 lần / lượt).
            </li>
            <li>
              <strong>Điều kiện chiến thắng:</strong> Đưa điểm gốc (LP) của đối thủ về <strong>0</strong>. Nếu hết 30
              phút hoặc hết Main Deck thì người còn <strong>LP cao hơn</strong> thắng (bằng LP → so tổng ATK trên sân →
              Hòa).
            </li>
          </ul>
        </div>

        <div className="lab-panel">
          <h2 className="section-title" style={{ color: 'var(--hud-rank-gold)', marginBottom: 12 }}>
            2. Trình tự 1 Lượt đấu (60 giây / lượt)
          </h2>
          <ol style={{ margin: 0, paddingLeft: 18, lineHeight: 1.75, fontSize: 13.5, color: '#dceeff' }}>
            <li>
              <strong>Rút bài:</strong> Mỗi người rút 5 lá đầu trận; người đi trước bỏ qua bước rút ở Lượt 1, từ Lượt 2
              mỗi đầu lượt tự động rút 1 lá từ Main Deck.
            </li>
            <li>
              <strong>Pha Hành động (Action):</strong>
              <br />• Đặt tối đa <strong>1 lá Nguyên tố</strong> (Công ngửa hoặc Thủ úp).
              <br />• Dùng tối đa <strong>1 Bài Phép</strong> hoặc úp <strong>1 Bài Bẫy</strong> vào 5 ô Phép/Bẫy.
              <br />• <strong>Tổng hợp Hợp chất</strong> từ Extra Deck (khung Tổng hợp tự lọc và <em>chỉ hiển thị</em>{' '}
              các hợp chất có thể tạo được từ các Nguyên tố bạn đang có).
              <br />• Bấm lá <strong>Thử Thách Hóa Học</strong> (tối đa 1 lần/lượt, 5 lần/trận) để mở ngẫu nhiên 1 trong
              52 câu hỏi THCS (20 giây) — trả lời đúng cộng <strong>+300 LP</strong>.
            </li>
            <li>
              <strong>Pha Chiến đấu (Battle — từ Lượt 2):</strong> Quy định <strong>tấn công tối đa 1 lần / lượt</strong>.
              Khi tấn công hiện thông báo giao chiến 2 lá bài + số LP bị trừ trong <strong>4 giây</strong> kèm âm thanh.
            </li>
          </ol>
        </div>
      </div>

      {/* 3. CÁC VÍ DỤ CỤ THỂ MINH HỌA TRỰC QUAN */}
      <div className="lab-panel" style={{ marginBottom: 18 }}>
        <h2 className="section-title" style={{ color: 'var(--cat-spell)', marginBottom: 14 }}>
          3. Các Ví Dụ Cụ Thể Trong Trận Đấu
        </h2>

        <div className="two-col-grid">
          {/* Ví dụ 1 */}
          <div className="guide-example-card">
            <div className="guide-ex-badge cyan">VÍ DỤ 1 · TỔNG HỢP HỢP CHẤT ĐƠN GIẢN</div>
            <h3 className="guide-ex-title">Tạo Nước (H₂O) không cần Cân Bằng</h3>
            <p className="guide-ex-body">
              • <strong>Đang có:</strong> Trên tay có <code>Hiđro (H)</code> và trên sân có <code>Oxi (O)</code>.
              <br />• <strong>Thao tác:</strong> Nhấn nút <strong>TỔNG HỢP</strong> → khung chỉ liệt kê các hợp chất tạo
              được từ <code>H</code> và <code>O</code> (ví dụ <strong>Nước H₂O</strong> — ATK 900 / DEF 1200).
              <br />• <strong>Quy tắc:</strong> Vì H₂O chỉ có 2 nguyên tố và chỉ số lớn nhất ≤ 2 (<em>Hợp chất đơn giản</em>),
              chỉ cần hiến tế <code>1 lá H + 1 lá O</code> là triệu hồi ngay <strong>H₂O</strong>, không cần lá{' '}
              <code>CB-∞</code>!
            </p>
          </div>

          {/* Ví dụ 2 */}
          <div className="guide-example-card">
            <div className="guide-ex-badge purple">VÍ DỤ 2 · TỔNG HỢP HỢP CHẤT PHỨC TẠP</div>
            <h3 className="guide-ex-title">Tạo Sắt(III) oxit (Fe₂O₃) hoặc CaCO₃ bằng CB-∞</h3>
            <p className="guide-ex-body">
              • <strong>Đang có:</strong> <code>Sắt (Fe)</code> + <code>Oxi (O)</code> + 1 lá{' '}
              <code>Cân Bằng nguyên tử (CB-∞)</code> trên tay.
              <br />• <strong>Quy tắc:</strong> Công thức <code>Fe₂O₃</code> có chỉ số <strong>3 ≥ 3</strong> (hoặc hợp
              chất có từ <strong>3 nguyên tố trở lên</strong> như <code>NaOH</code>, <code>CaCO₃</code>,{' '}
              <code>CuSO₄</code>) được xếp loại <em>Hợp chất phức tạp</em>.
              <br />• <strong>Kết quả:</strong> Hiến tế <code>Fe + O + CB-∞</code> → triệu hồi ngay{' '}
              <strong>Fe₂O₃ (ATK 1000 / DEF 1300)</strong>! (Lưu ý: CB-∞ chỉ bù chỉ số, không thay thế nguyên tố thiếu).
            </p>
          </div>

          {/* Ví dụ 3 */}
          <div className="guide-example-card">
            <div className="guide-ex-badge amber">VÍ DỤ 3 · BÀI PHÒNG THỦ ÚP & TÍNH SÁT THƯƠNG LP</div>
            <h3 className="guide-ex-title">Bẫy đối thủ bằng Đồng (Cu) úp thế Thủ</h3>
            <p className="guide-ex-body">
              • <strong>Tình huống:</strong> Bạn đặt <code>Đồng (Cu · ATK 500 / DEF 900)</code> ở{' '}
              <strong>Thế Thủ (Úp bài)</strong>. Đối thủ chỉ thấy mặt sau <code>🛡️ THỦ · ÚP (???)</code>.
              <br />• <strong>Giao chiến:</strong> Lượt sau, đối thủ dùng <code>Natri (Na · ATK 800)</code> tấn công vào
              lá úp của bạn (dùng hết 1/1 lần tấn công trong lượt).
              <br />• <strong>Kết quả:</strong> Lá <code>Cu</code> lập tức <strong>lật ngửa</strong>! Vì{' '}
              <code>ATK 800 &lt; DEF 900</code>, đối thủ bị phản sát thương{' '}
              <strong>900 − 800 = −100 LP</strong> (LP đối thủ giảm <code>4.000 → 3.900</code>), lá <code>Cu</code> vẫn
              trụ vững và banner giao chiến hiện 4 giây!
            </p>
          </div>

          {/* Ví dụ 4 */}
          <div className="guide-example-card">
            <div className="guide-ex-badge green">VÍ DỤ 4 · PHÉP, BẪY & LÁ THỬ THÁCH (5 LẦN)</div>
            <h3 className="guide-ex-title">Dùng Axit loãng, Bẫy Trung hòa & Hồi LP 5 lần</h3>
            <p className="guide-ex-body">
              • <strong>Phép & Bẫy:</strong> Bạn dùng <code>Axit loãng</code> vào <code>Nhôm (Al)</code> của đối thủ →
              gây <code>300 − 200 = 100 LP</code> (do Nhôm giảm 200 sát thương). Nếu đối thủ đang úp bẫy{' '}
              <code>Trung hòa</code> ở 1 trong 5 ô Phép/Bẫy và có <code>NaOH</code> trên sân → bẫy tự lật hóa giải hoàn
              toàn!
              <br />• <strong>Thử Thách 5 lần:</strong> Khi LP tụt còn <code>3.400 LP</code>, bạn nhấn thẻ{' '}
              <strong>❓ THỬ THÁCH HÓA HỌC (5/5)</strong> → trả lời đúng 1 câu ngẫu nhiên trong 52 câu hỏi THCS trong 20s
              → cộng ngay <strong>+300 LP</strong> lên <code>3.700 LP</code> (còn 4/5 lần dùng).
            </p>
          </div>
        </div>
      </div>

      {/* 4. CHẾ ĐỘ ĐẤU VỚI AI */}
      <div className="lab-panel">
        <h2 className="section-title" style={{ color: 'var(--cat-compound)', marginBottom: 10 }}>
          4. Quy tắc Khi Thi Đấu Với AI
        </h2>
        <p style={{ margin: 0, fontSize: 13.5, lineHeight: 1.7, color: '#dceeff' }}>
          • Khi tới lượt AI, AI sẽ đặt bài / tổng hợp lên sân trước và <strong>chờ đúng 5 giây</strong> để bạn quan sát
          thế trận rồi mới thực hiện đòn tấn công (hiện đồng hồ đếm ngược 5s và banner giao chiến 4s).
          <br />• <strong>AI Cơ bản (Easy):</strong> Lối chơi nhẹ nhàng phù hợp làm quen luật chơi, đặt Nguyên tố và
          tổng hợp đơn giản.
          <br />• <strong>Thử thách AI (Hard):</strong> Lối chơi chiến thuật cao, ưu tiên ghép hợp chất mạnh trong 66
          Extra Deck, dùng combo Oxi / Axit loãng / Bẫy và thế Thủ úp thông minh.
        </p>
      </div>
    </div>
  );
}

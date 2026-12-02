import { useEffect, useState } from 'react';
import { api } from '../services/apiClient';
import type { ActionLogEntryDto, LeaderboardEntryDto, MatchHistoryEntryDto } from '../types/api';

export function HistoryLeaderboardPage() {
  const [tab, setTab] = useState<'leaderboard' | 'history'>('leaderboard');
  const [leaderboard, setLeaderboard] = useState<LeaderboardEntryDto[]>([]);
  const [history, setHistory] = useState<MatchHistoryEntryDto[]>([]);
  const [selectedLogs, setSelectedLogs] = useState<{ entry: MatchHistoryEntryDto; logs: ActionLogEntryDto[] } | null>(null);

  useEffect(() => {
    void Promise.all([api.getLeaderboard(50), api.getHistory()]).then(([lb, hist]) => {
      setLeaderboard(lb);
      setHistory(hist);
    });
  }, []);

  const openReplayLog = async (matchId: string) => {
    const detail = await api.getHistoryDetail(matchId);
    setSelectedLogs(detail);
  };

  return (
    <div className="page-shell">
      <div className="lab-panel">
        <div className="lab-panel-header">
          <h2 className="section-title">🏆 BẢNG XẾP HẠNG & LỊCH SỬ TRẬN ĐẤU</h2>
          <div className="tabs-row" style={{ marginBottom: 0 }}>
            <button className={`tab-btn ${tab === 'leaderboard' ? 'active' : ''}`} onClick={() => setTab('leaderboard')}>
              🏆 Bảng xếp hạng ({leaderboard.length})
            </button>
            <button className={`tab-btn ${tab === 'history' ? 'active' : ''}`} onClick={() => setTab('history')}>
              📜 Lịch sử trận của tôi ({history.length})
            </button>
          </div>
        </div>

        {tab === 'leaderboard' ? (
          <table className="data-table">
            <thead>
              <tr>
                <th>#</th>
                <th>Người chơi</th>
                <th>Hạng</th>
                <th>Rating (MMR)</th>
                <th>Số trận</th>
                <th>Thắng / Thua / Hòa</th>
              </tr>
            </thead>
            <tbody>
              {leaderboard.map((row) => (
                <tr key={row.playerId}>
                  <td style={{ fontFamily: 'var(--font-mono)', fontWeight: 800, color: 'var(--hud-rank-gold)' }}>
                    #{row.position}
                  </td>
                  <td style={{ fontWeight: 700 }}>{row.displayName}</td>
                  <td style={{ color: 'var(--hud-rank-gold)', fontWeight: 700 }}>{row.rankTier}</td>
                  <td style={{ fontFamily: 'var(--font-mono)', fontWeight: 700 }}>{row.rating}</td>
                  <td>{row.matchesPlayed}</td>
                  <td>
                    <span style={{ color: 'var(--cat-spell)' }}>{row.wins}W</span> /{' '}
                    <span style={{ color: '#ff8c88' }}>{row.losses}L</span> / {row.draws}D
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : history.length === 0 ? (
          <p className="muted-text" style={{ padding: 20 }}>
            Chưa có trận đấu hoàn thành nào trong lịch sử.
          </p>
        ) : (
          <table className="data-table">
            <thead>
              <tr>
                <th>Chế độ</th>
                <th>Đối đầu</th>
                <th>LP Cuối</th>
                <th>Số lượt</th>
                <th>Kết quả</th>
                <th>Nhật ký</th>
              </tr>
            </thead>
            <tbody>
              {history.map((h) => (
                <tr key={h.matchId}>
                  <td>{h.mode}</td>
                  <td>
                    {h.player1Name} vs {h.player2Name}
                  </td>
                  <td style={{ fontFamily: 'var(--font-mono)' }}>
                    {h.finalLpP1} – {h.finalLpP2}
                  </td>
                  <td>{h.totalTurns}</td>
                  <td style={{ fontWeight: 700, color: h.winnerName ? 'var(--cat-spell)' : 'var(--hud-turn-gold)' }}>
                    {h.winnerName ? `Thắng: ${h.winnerName}` : 'Hòa'}
                  </td>
                  <td>
                    <button className="btn btn-ghost btn-sm" onClick={() => void openReplayLog(h.matchId)}>
                      Xem log
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      {selectedLogs && (
        <div className="modal-backdrop" onClick={() => setSelectedLogs(null)}>
          <div className="modal-box" onClick={(e) => e.stopPropagation()}>
            <div className="modal-header">
              <div>
                <h3 className="section-title">
                  📜 Nhật ký trận: {selectedLogs.entry.player1Name} vs {selectedLogs.entry.player2Name}
                </h3>
                <p className="muted-text">
                  LP cuối: {selectedLogs.entry.finalLpP1} – {selectedLogs.entry.finalLpP2} · {selectedLogs.entry.totalTurns} lượt
                </p>
              </div>
              <button className="btn btn-ghost btn-sm" onClick={() => setSelectedLogs(null)}>
                ✕ Đóng
              </button>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6, maxHeight: 420, overflowY: 'auto' }}>
              {selectedLogs.logs.map((l) => (
                <div key={l.sequenceNumber} style={{ fontSize: 13, padding: '6px 10px', background: 'var(--bg-card-formula)', borderRadius: 6 }}>
                  <strong style={{ color: 'var(--hud-turn-gold)' }}>[Lượt {l.turnNumber}]</strong> {l.summaryVi}
                </div>
              ))}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

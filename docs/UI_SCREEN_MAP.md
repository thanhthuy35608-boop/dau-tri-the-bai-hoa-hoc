# BẢN ĐỒ ÁNH XẠ MÀN HÌNH – USE CASE – CODE (`UI_SCREEN_MAP.md`)

| STT | Màn hình / Overlay | React Component (`Client/src/`) | Use Case | API Endpoint / SignalR / Service |
|---|---|---|---|---|
| 01 | Đăng nhập / Đăng ký | `pages/AuthPage.tsx` | UC07 | `POST /api/auth/login`, `POST /api/auth/register` (`AuthAndProfileService`) |
| 02 | Trang chủ / Main Menu | `pages/LobbyAndMenuPages.tsx` (`MainMenuPage`) | UC07–UC10 | `GET /api/auth/me`, `POST /api/rooms/practice-ai` |
| 03 | Hồ sơ người chơi / Rank / Khôi phục Save | `pages/LobbyAndMenuPages.tsx` (`ProfilePage`) | UC07, UC11 | `PUT /api/auth/profile`, `POST /api/matches/load/{saveKey}` |
| 04 | Đấu nhanh 1v1 / Hàng đợi ghép trận | `pages/LobbyAndMenuPages.tsx` (`QuickMatchPage`) | UC08 | `POST /api/rooms/quick-match`, `MatchFound` SignalR (`RoomAndMatchmakingService`) |
| 05 | Tạo phòng / Nhập mã phòng | `pages/LobbyAndMenuPages.tsx` (`PrivateRoomPage`) | UC09 | `POST /api/rooms/create`, `POST /api/rooms/join` |
| 06 | Lobby phòng & Sẵn sàng | `pages/LobbyAndMenuPages.tsx` (`PrivateRoomPage`) | UC01, UC09 | `POST /api/rooms/ready`, `RoomUpdated` SignalR (`MatchHub`) |
| 07 | Bộ bài chuẩn & Thư viện thẻ (40/20/Dự phòng) | `pages/DeckLibraryPage.tsx` | UC10 | `GET /api/decks/catalog`, `GET /api/decks/standard` (`JsonCatalogLoader`) |
| 08 | Chi tiết lá bài / Kiến thức THCS | `components/CardDetailModal.tsx` | UC10 | Đọc `CardData` từ catalog chuẩn Excel V2.2 |
| 09 | Màn đấu bài 1v1 (5 ô quái + 2 ô Phép/Bẫy) | `pages/BattleArenaPage.tsx` | UC01–UC05 | `POST /api/matches/{id}/action`, `MatchUpdated` SignalR (`RuleEngine`) |
| 10 | Modal Tổng hợp Hợp chất & Cân Bằng | `components/SynthesisModal.tsx` | UC03 | `SynthesizeCompoundCommand` (`SynthesisResolver`) |
| 11 | Modal Câu hỏi Thử Thách 20 giây | `components/ChallengeModal.tsx` | UC06 | `ActivateChallengeCommand`, `AnswerChallengeCommand` (`QuestionResolver`) |
| 12 | Kết quả trận / Nhật ký / Rematch | `pages/BattleArenaPage.tsx` (`MatchResultModal`) | UC01, UC11, UC12 | `POST /api/matches/{id}/rematch` |
| 13 | Lịch sử trận & Bảng xếp hạng | `pages/LobbyAndMenuPages.tsx` (`HistoryLeaderboardPage`) | UC11 | `GET /api/matches/history`, `GET /api/auth/leaderboard` |
| 14 | Cài đặt Âm thanh & Hướng dẫn luật V2.2 | `pages/LobbyAndMenuPages.tsx` (`SettingsGuidePage`) | UC12 | `PUT /api/auth/audio`, `services/audioManager.ts` |
| 15 | Pause / Settings Overlay trong trận | `pages/BattleArenaPage.tsx` (`InMatchOverlay`) | UC12 | `audioManager` (giữ nguyên đồng hồ server trận online) |

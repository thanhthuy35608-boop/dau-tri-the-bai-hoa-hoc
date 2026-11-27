# ĐẶC TẢ LƯỢC ĐỒ DỮ LIỆU & SAVE/LOAD (`DATA_SCHEMA.md`)

## 1. Tệp cấu hình ngoài (`data/*.json`, schemaVersion `"2.2.0"`)
- `data/cards.json`: 48 thẻ (`id`, `originalCode`, `figmaPrimaryCode`, `figmaCopyCodes`, `deckArea`, `category`, `name`, `symbol`, `atk`, `def`, `standardQuantity`, `isStandard`, `borderTier`, `effectText`, `chemistryKnowledge`, `topic`, `scientificNote`, `formula`, `requiresHeating`, `questionId`, `artworkPath`).
- `data/standard_deck_v2_2.json`: `deckId = "StandardDeckV2_2"`, `mainDeckCount = 40`, `extraDeckCount = 20`, danh sách `mainDeck[]` và `extraDeck[]`.
- `data/questions_v2_2.json`: 12 câu hỏi (`questionId`, `linkedCardId`, `prompt`, `options[4]`, `correctOptionIndex`, `explanation`, `timeLimitSeconds = 20`, `rewardLp = 300`, `isStandardDeck`).
- `data/rules_v2_2.json`: toàn bộ hằng số luật (4000/5000 LP, 60s turn, 1800s match, 20s challenge, 5 monster slots, 2 spell/trap slots, `roomCodeLength`, `reconnectGraceSeconds`, các cờ xử lý `OPEN_QUESTIONS.md`).
- `data/balance_config.json`: tham số `matchmaking`, `ai` (`easyThinkDelayMs`, `hardWeights`), `cardModifiers`.

## 2. Schema Snapshot Save/Load (`GameStateSnapshotDto`)
Lưu đồng bộ trạng thái **cả phân hệ TV1 (`Match`) lẫn TV2 (`Room/Players/Settings`)**:
```json
{
  "schemaVersion": "2.2.0",
  "savedAtUtc": "2026-11-25T15:00:00Z",
  "matchId": "guid",
  "roomId": "guid-or-null",
  "roomCode": "A7K9P2",
  "mode": "PrivateRoom",
  "status": "Playing",
  "startedAtUtc": "...",
  "matchDeadlineUtc": "...",
  "turnNumber": 4,
  "turnDeadlineUtc": "...",
  "activePlayerId": "guid",
  "firstPlayerId": "guid",
  "currentPhase": "Action",
  "version": 18,
  "processedActionIds": ["guid"],
  "players": [
    {
      "playerId": "guid",
      "displayName": "...",
      "rankTier": "Đồng III",
      "rating": 1000,
      "lifePoints": 3700,
      "mainDeckCardIds": ["CARD-001", "..."],
      "hand": [ { "instanceId": "guid", "cardId": "CARD-001", "position": "Attack" } ],
      "monsterSlots": [ null, { "instanceId": "guid", "cardId": "CARD-026", "position": "Defense", "modifiers": [] }, null, null, null ],
      "spellTrapSlots": [ null, null ],
      "graveyard": [],
      "extraDeckRemaining": { "CARD-026": 2 },
      "elementsPlacedThisTurn": 1,
      "spellsActivatedThisTurn": 0,
      "challengesUsedThisTurn": 0,
      "challengesUsedInMatch": 1,
      "heatingUnlockedThisTurn": false,
      "sacrificeLogs": []
    }
  ],
  "activeChallenge": null,
  "actionLogs": []
}
```
- **Lưu ý bảo mật:** Snapshot đầy đủ chỉ lưu phía server (`JsonSaveStorage` / SQLite). Client chỉ nhận `MatchViewDto` đã che bài úp/thứ tự rút của đối thủ và ẩn `correctOptionIndex`.
- **Xử lý lỗi:** Nếu thiếu `schemaVersion`, lệch version, JSON hỏng cú pháp, thiếu `players` (khác 2), hoặc `lifePoints` ngoài `[0, 5000]`, `JsonSaveStorage` ném `SaveCorruptedException` (không crash app, không `catch {}` rỗng).

## 3. Lược đồ SQLite (EF Core)
- `Players`: `Id (PK)`, `Username (Unique)`, `DisplayName`, `PasswordHash`, `AvatarKey`, `Rating`, `RankTier`, `TotalMatches`, `Wins`, `Losses`, `Draws`, `BgmEnabled`, `SfxEnabled`, `BgmVolume`, `SfxVolume`, `CreatedAtUtc`, `LastSeenAtUtc`.
- `MatchHistories`: `MatchId (PK)`, `Mode`, `RoomCode`, `PlayerAId`, `PlayerBId`, `PlayerAName`, `PlayerBName`, `WinnerPlayerId`, `EndReason`, `FinalLpA`, `FinalLpB`, `TotalTurns`, `StartedAtUtc`, `EndedAtUtc`, `DetailLogJson`.
- `SavedMatches`: `SaveId (PK)`, `MatchId`, `OwnerPlayerId`, `SnapshotJson`, `SavedAtUtc`.

# TỪ ĐIỂN MIỀN (`DOMAIN_DICTIONARY.md`)

> Quy ước C#/.NET: mọi lớp thực thể/VO đặt trong `ChemistryCardGame.Core` và `ChemistryCardGame.Contracts`, có hành vi/bất biến rõ ràng (không dùng Anemic Model rỗng).

| Tên lớp / VO | Phân hệ | Loại | Thuộc tính cốt lõi | Hành vi chính | Bất biến (Invariants) |
|---|---|---|---|---|---|
| `PlayerAccount` | TV2 | Entity | `PlayerId`, `Username`, `PasswordHash`, `Profile`, `Rank`, `Stats`, `PresenceState` | `VerifyPassword()`, `SetPresence()`, `RecordMatchResult()` | `Username` không rỗng (`>=3` ký tự); không bao giờ trả `PasswordHash` |
| `PlayerRank` | TV2 | Value Object | `Rating`, `Tier` | `ApplyMatchOutcome()`, `ComputeTier()` | `Rating >= 0`; **tuyệt đối không cộng ATK/DEF/LP** |
| `PlayerStats` | TV2 | Entity | `TotalMatches`, `Wins`, `Losses`, `Draws` | `RecordWin()`, `RecordLoss()`, `RecordDraw()` | `TotalMatches == Wins + Losses + Draws` |
| `RoomCode` | TV2 | Value Object | `Value` (6 ký tự) | `Create()`, `Parse()`, `Generate()` | Chỉ chứa ký tự hợp lệ (loại `O/0/I/1`), độ dài cấu hình |
| `MatchRoom` | TV2 | Entity | `RoomId`, `Code`, `HostPlayerId`, `Participants`, `Status`, `ExpiresAt` | `Join()`, `Leave()`, `SetReady()`, `StartMatch()`, `Close()` | Tối đa 2 người; không tự join phòng mình; hết hạn không cho join |
| `MatchmakingTicket` | TV2 | Entity | `TicketId`, `PlayerId`, `Rating`, `EnqueuedAt`, `Status` | `GetAllowedRatingSpread()`, `Cancel()`, `MarkMatched()` | Mỗi người tối đa 1 ticket `Active` |
| `CardDefinition` *(abstract)* | Chung | Entity | `CardId`, `OriginalCode`, `Name`, `Symbol`, `Category`, `DeckArea`, `BaseAtk`, `BaseDef`, `EffectKey` | `CanBePlacedOnMonsterZone()`, `GetSummary()` | `BaseAtk >= 0`, `BaseDef >= 0`, `OriginalCode > 0` |
| `ElementCard` | Chung | Entity (`CardDefinition`) | `ElementSymbol`, `IsMetal`, `IsBeforeHydrogen` | `CanBePlacedOnMonsterZone() => true` | Thuộc nhóm Nguyên tố/đơn chất |
| `CompoundCard` | Chung | Entity (`CardDefinition`) | `Formula`, `RequiresHeating` | `IsComplexCompound()`, `GetDistinctElements()` | Tổng hợp từ Extra Deck theo `Formula` |
| `SpellCard` / `TrapCard` / `ChallengeCard` | Chung | Entity (`CardDefinition`) | `SpellKind` / `TriggerEvent` / `QuestionId` | `CanActivateInActionPhase()` | Thử Thách không chiếm ô sân |
| `CardInstance` | Chung | Entity | `InstanceId`, `Definition`, `OwnerId`, `Zone`, `Position`, `HasAttackedThisTurn`, `HasChangedPositionThisTurn`, `Modifiers` | `ChangePosition()`, `MarkAttacked()`, `GetEffectiveAtk()`, `GetEffectiveDef()`, `AddModifier()`, `TickModifiers()` | `InstanceId` duy nhất; đổi thế 1 lần/lượt trước tấn công; ATK/DEF hiệu lực `>= 0` |
| `FieldSlot` | TV1 | Entity | `SlotIndex`, `Occupant` | `Place()`, `Remove()`, `IsEmpty` | Tối đa 1 `CardInstance` trong slot |
| `DuelBoard` | TV1 | Entity | `MonsterSlots[5]`, `SpellTrapSlots[2]` | `PlaceMonster()`, `RemoveMonster()`, `SetSpellTrap()`, `GetActiveMonsters()` | Luôn đúng `5` ô Nguyên tố/Hợp chất và `2` ô Phép/Bẫy |
| `LifePointManager` | TV1 | Entity | `CurrentLp`, `MaxLp` | `ApplyDamage()`, `Heal()`, `IsDepleted` | `0 <= CurrentLp <= 5000` |
| `PlayerMatchState` | TV1 | Entity | `PlayerId`, `LifePoints`, `Board`, `MainDeck`, `Hand`, `ExtraDeck`, `Graveyard`, `SacrificeLogs`, quotas | `DrawCard()`, `ConsumeElement()`, `RecordChallengeUsed()`, `ResetTurnCounters()` | `ChallengesUsedInMatch <= 3`, `ElementsPlacedThisTurn <= 1` |
| `MatchSession` | TV1 | Aggregate Root | `MatchId`, `RoomId`, `Mode`, `PlayerA`, `PlayerB`, `ActivePlayerId`, `TurnNumber`, `CurrentPhase`, `Version`, `ProcessedActionIds`, `ActiveChallenge`, `ActionLogs` | `ExecuteCommand()`, `AdvancePhase()`, `EndTurn()`, `ResolveTimeout()`, `CheckVictory()` | Chống gửi trùng `ActionId`; Guard theo `CurrentPhase` & `ActivePlayerId` |

# ĐẶC TẢ THUẬT TOÁN & ĐỘ PHỨC TẠP (`ALGORITHMS.md`)

> Đáp ứng tiêu chí 3.3 Checklist MI4090 (Nhóm 02 người): ≥4 thuật toán thực chất (≥2 cho TV1, ≥2 cho TV2), có giả mã, lớp chịu trách nhiệm, độ phức tạp Big-O và các trường hợp biên.

---

## 1. TV1 – Thuật toán 1: `SynthesisResolver` (Phân loại & Thanh toán Tổng hợp Nguyên tử)
- **Lớp thực thi:** `ChemistryCardGame.Core.Rules.SynthesisResolver`
- **Đầu vào:** `PlayerMatchState player`, `CardId targetCompoundId`, `IReadOnlyList<Guid> selectedIngredientInstanceIds`, `Guid? selectedBalanceInstanceId`, `RuleConfig rules`.
- **Đầu ra:** `SynthesisResult` (thành công: hợp chất đặt lên sân + `SacrificeRecord`; thất bại: ném `MatchRuleViolationException` mà **không trừ bất kỳ lá bài nào**).
- **Giả mã:**
```text
FUNCTION ResolveSynthesis(player, targetCompoundId, ingredientIds, balanceId, rules):
  1. IF player.Board.HasFreeMonsterSlot() == false AND none of ingredientIds is on Field THEN THROW "Sân đã đầy 5 ô"
  2. compoundInstance <- player.FindAvailableExtraDeckCopy(targetCompoundId)
     IF compoundInstance == null THEN THROW "Hợp chất không còn trong Extra Deck"
  3. formula <- compoundInstance.Formula   // Dictionary<ElementSymbol, int>
  4. IF compoundInstance.RequiresHeating AND NOT player.HeatingUnlockedThisTurn THEN THROW "Cần kích hoạt Đun nóng"
  5. distinctElements <- Keys(formula)     // E loại nguyên tố khác nhau
  6. isComplex <- (Count(distinctElements) >= 3) OR (ANY count in Values(formula) >= 3)
  7. // Xác thực nguyên liệu không trùng ID và tồn tại trong Hand/Field của player
     selectedInstances <- ValidateAndResolveUniqueInstances(player, ingredientIds, rules.SynthesisSourceZone)
     coveredElements <- EmptySet()
     FOR each inst in selectedInstances:
       IF inst.Definition is NOT ElementCard THEN THROW "Nguyên liệu phải là Nguyên tố"
       IF inst.ElementSymbol NOT IN formula THEN THROW "Nguyên tố dư thừa không thuộc công thức"
       IF inst.ElementSymbol IN coveredElements THEN THROW "Mỗi loại nguyên tố chỉ chọn 1 lá đại diện"
       Add(coveredElements, inst.ElementSymbol)
     IF Count(coveredElements) != Count(distinctElements) THEN THROW "Thiếu nguyên tố thành phần"
  8. IF isComplex:
       IF balanceId == null THEN THROW "Hợp chất phức tạp cần đúng 1 lá Cân Bằng"
       balanceInst <- ValidateBalanceInHand(player, balanceId)
     ELSE:
       IF balanceId != null THEN THROW "Hợp chất đơn giản không dùng Cân Bằng"
  9. // Giao dịch nguyên tử: chỉ trừ sau khi mọi kiểm tra đều đạt
     sacrifices <- EmptyList<SacrificeRecord>()
     FOR each inst in selectedInstances:
       origin <- RemoveFromHandOrField(player, inst)
       MoveToGraveyard(player, inst)
       Append(sacrifices, SacrificeRecord(inst.InstanceId, origin))
     IF isComplex: MoveBalanceFromHandToGraveyard(player, balanceInst)
     MoveExtraDeckCopyToBoard(player, compoundInstance)
     RecordSynthesisLog(player, compoundInstance.InstanceId, sacrifices)
     RETURN Success(compoundInstance)
```
- **Độ phức tạp:** Thời gian $O(K + H)$ với $K \le 3$ là số nguyên tố trong công thức và $H \le 40$ là số lá trên tay/sân; Bộ nhớ $O(K)$.
- **Trường hợp biên:** Thiếu 1 nguyên tố dù có Cân Bằng (bị chặn); dùng Cân Bằng cho hợp chất đơn giản `H₂O`/`HCl` (bị chặn); trùng `InstanceId`; hết slot sân nhưng 1 nguyên liệu đang nằm trên sân giải phóng ô (hợp lệ); hủy/timeout 60s trước bước 9 (không mất lá nào).

---

## 2. TV1 – Thuật toán 2: `CombatResolver` (Giải quyết Chiến đấu & Tấn công trực tiếp)
- **Lớp thực thi:** `ChemistryCardGame.Core.Rules.CombatResolver`
- **Đầu vào:** `MatchSession session`, `PlayerMatchState attackerOwner`, `PlayerMatchState defenderOwner`, `Guid attackerInstanceId`, `Guid? targetInstanceId`.
- **Đầu ra:** `CombatResolutionResult` (sát thương LP hai bên, các lá bị đưa vào Mộ, kích hoạt thắng/thua).
- **Giả mã:**
```text
FUNCTION ResolveAttack(session, attackerOwner, defenderOwner, attackerId, targetId):
  1. attacker <- ValidateOnBoard(attackerOwner, attackerId)
  2. IF attacker.Position != Attack OR attacker.HasAttackedThisTurn OR attacker.CannotAttackTurns > 0:
       THROW MatchRuleViolationException("Lá không thể tấn công")
  3. oppMonsters <- defenderOwner.Board.GetActiveMonsters()
  4. IF targetId == null:
       IF Count(oppMonsters) > 0 THEN THROW "Đối thủ còn bài trên sân, không thể tấn công trực tiếp"
       dmg <- attacker.GetEffectiveAtk(session)
       IF attacker.OriginalCode == 4 (Natri): dmg <- dmg + 300
       defenderOwner.LifePoints.ApplyDamage(dmg)
       attacker.MarkAttacked()
       RETURN DirectAttackResult(dmg)
  5. target <- ValidateOnBoard(defenderOwner, targetId)
  6. IF attacker.OriginalCode == 4 (Natri) AND target.OriginalCode == 26 (H2O):
       THROW MatchRuleViolationException("Natri không được chọn H2O làm mục tiêu")
  7. atkScore <- attacker.GetEffectiveAtk(session, target) // +200 ATK nếu HCl đánh Mg/Al/Zn/Fe
  8. IF target.Position == Attack:
       defScore <- target.GetEffectiveAtk(session)
       IF atkScore > defScore:
         defenderOwner.LifePoints.ApplyDamage(atkScore - defScore)
         DestroyToGraveyard(defenderOwner, target)
       ELSE IF atkScore < defScore:
         attackerOwner.LifePoints.ApplyDamage(defScore - atkScore)
         DestroyToGraveyard(attackerOwner, attacker)
       ELSE:
         DestroyBothToGraveyard(attackerOwner, attacker, defenderOwner, target)
     ELSE (Defense):
       defScore <- target.GetEffectiveDef(session)
       IF atkScore > defScore:
         DestroyToGraveyard(defenderOwner, target)
       ELSE IF atkScore < defScore:
         attackerOwner.LifePoints.ApplyDamage(defScore - atkScore)
       // Bằng nhau: không mất LP, không hủy
  9. attacker.MarkAttacked()
  10. CheckLifePointVictory(session)
```
- **Độ phức tạp:** Thời gian $O(M + E)$ với $M \le 5$ số ô sân mỗi bên và $E$ số hiệu ứng đang hoạt động; Bộ nhớ $O(1)$.
- **Trường hợp biên:** LP giảm xuống `<= 0` kẹp đúng về `0` và kết thúc trận ngay; Natri nhắm `H₂O` bị chặn; mục tiêu ở thế Thủ có `DEF > ATK` gây sát thương ngược cho bên tấn công nhưng không phá hủy lá thủ; đổi thế bị khóa sau `MarkAttacked()`.

---

## 3. TV2 – Thuật toán 3: `DeckShuffler` (Fisher–Yates Shuffle Độc lập Phía Server)
- **Lớp thực thi:** `ChemistryCardGame.Core.Decks.DeckShuffler`
- **Đầu vào:** `IReadOnlyList<CardInstance> orderedDeck`, `IRandomProvider rng`.
- **Đầu ra:** `IReadOnlyList<CardInstance>` đã hoán vị đồng đều.
- **Giả mã:**
```text
FUNCTION Shuffle(cards, rng):
  1. copy <- ToMutableList(cards)
  2. FOR i FROM Count(copy) - 1 DOWNTO 1:
       j <- rng.NextInt(0, i + 1)   // 0 <= j <= i, phân phối đều
       Swap(copy[i], copy[j])
  3. RETURN AsReadOnly(copy)
```
- **Độ phức tạp:** Thời gian $O(n)$ với $n = 40$; Bộ nhớ $O(n)$.
- **Trường hợp biên:** Danh sách rỗng hoặc 1 phần tử trả về bản sao nguyên vẹn không lỗi; hai người chơi trong cùng ván gọi `Shuffle` độc lập không dùng chung seed cố định ở production (`CryptoRandomProvider`) nhưng hỗ trợ seed giả lập trong Unit Test.

---

## 4. TV2 – Thuật toán 4: `MatchmakingEngine` (Ghép cặp theo Rank & Thời gian chờ)
- **Lớp thực thi:** `ChemistryCardGame.Core.Matchmaking.MatchmakingEngine`
- **Đầu vào:** `IReadOnlyList<MatchmakingTicket> activeTickets`, `DateTimeOffset now`, `MatchmakingBalanceConfig config`.
- **Đầu ra:** Danh sách `MatchPair(TicketA, TicketB)` hợp lệ.
- **Giả mã:**
```text
FUNCTION FindMatches(tickets, now, config):
  1. valid <- Filter(tickets, t => t.Status == Active)
     SortByEnqueuedTimeAsc(valid)
     pairedIds <- EmptySet<Guid>()
     pairs <- EmptyList<MatchPair>()
  2. FOR i FROM 0 TO Count(valid) - 1:
       a <- valid[i]
       IF a.PlayerId IN pairedIds THEN CONTINUE
       waitA <- Max(0, (now - a.EnqueuedAt).TotalSeconds)
       spreadA <- Min(config.MaxWindow, config.BaseWindow + waitA * config.ExpansionPerSec)
       bestJ <- -1; bestDiff <- Infinity
       FOR j FROM i + 1 TO Count(valid) - 1:
         b <- valid[j]
         IF b.PlayerId IN pairedIds OR b.PlayerId == a.PlayerId THEN CONTINUE
         waitB <- Max(0, (now - b.EnqueuedAt).TotalSeconds)
         spreadB <- Min(config.MaxWindow, config.BaseWindow + waitB * config.ExpansionPerSec)
         diff <- Abs(a.Rating - b.Rating)
         IF diff <= Max(spreadA, spreadB) AND diff < bestDiff:
           bestDiff <- diff; bestJ <- j
       IF bestJ != -1:
         b <- valid[bestJ]
         Add(pairedIds, a.PlayerId); Add(pairedIds, b.PlayerId)
         Append(pairs, MatchPair(a, b))
  3. RETURN pairs
```
- **Độ phức tạp:** Thời gian $O(n \log n + n^2)$ với $n$ là số người đang tìm trận đồng thời; Bộ nhớ $O(n)$.
- **Trường hợp biên:** Hàng đợi 0 hoặc 1 người trả về rỗng; cùng `PlayerId` bị loại trừ chống tự ghép; hai người chênh lệch rating lớn được ghép sau khi đủ thời gian mở rộng ngưỡng; xử lý hủy đồng thời qua `Ticket.Status`.

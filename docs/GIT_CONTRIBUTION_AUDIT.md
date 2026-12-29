# KIỂM TOÁN ĐÓNG GÓP GIT CỦA TV1 (`docs/GIT_CONTRIBUTION_AUDIT.md`)

Tài liệu đối chiếu đóng góp thực tế của **TV1 – Phạm Thanh Tú** trên nhánh `feature/tv1-gameplay-improvements` (tách từ commit gốc `4c8ba89` trên `main`) với danh tính Git đã xác nhận:

- **User Name:** `ptt28042006-droid`
- **Email:** `ptt28042006@gmail.com`
- **Nhánh:** `feature/tv1-gameplay-improvements`
- **Repository:** `https://github.com/thanhthuy35608-boop/dau-tri-the-bai-hoa-hoc.git`

---

## 1. Phạm vi Kỹ thuật TV1 Đã Thực hiện

1. **Refactor đa hình `CardDefinition` (TASK 01):**
   - Bổ sung các hợp đồng ảo tại `CardDefinition.cs`: `CanActivateAsSpell()`, `CanSetAsTrap()`, `GetElementSymbol()`, `IsDiluteAcidSusceptible()`, `GetSynthesisRecipe()`, `GetLinkedQuestionCode()`.
   - Ghi đè hành vi chuyên biệt tại các lớp con trong `CardSubclasses.cs` (`ElementCard`, `CompoundCard`, `SpellCard`, `TrapCard`, `ChallengeCard`).
   - Loại bỏ toàn bộ các kiểm tra/ép kiểu `is ElementCard`, `is CompoundCard`, `is SpellCard`, `is TrapCard`, `is ChallengeCard` khỏi `SynthesisResolver`, `CombatResolver`, `EffectResolver`, `PlayerMatchState`, `QuestionResolver`, và `RuleEngine`. Chuyển kiểu `SynthesisPlan.RecipeCard` từ `CompoundCard` sang `CardDefinition`.
2. **Nâng cấp `SynthesisResolver` (TASK 02):**
   - Siết kiểm tra chuỗi công thức trong `ParseChemicalFormula` (từ chối ký tự không hợp lệ, ngoặc rỗng `()`, chỉ số không dương).
   - Bổ sung kiểm tra `null`, phần tử ngoài mong đợi, và trùng lặp `InstanceId` nguyên liệu trong `ValidateAndPlan`.
   - Rà soát điều kiện biên trước mọi thay đổi trạng thái trong `ExecuteAtomic` (đảm bảo thất bại không làm mất bài hay tiêu hao cờ `IsHeatingActive`).
3. **Củng cố `CombatResolver` & `TurnPhaseState` (TASK 03 & TASK 04):**
   - Siết điều kiện cấm tấn công lượt đầu trong `CombatResolver.ResolveAttack` (`turnNumber <= 1`).
   - Bổ sung `EndPhaseState` và đăng ký vào `TurnPhaseStateFactory` để không còn pha `TurnPhase.End` bị thiếu concrete state.
   - Bổ sung khóa trạng thái bất biến khi trận đấu đã `TurnPhase.Finished` trong `TurnManager` (`TransitionTo`, `EnterDiscardPending`, `ExitDiscardPending`, `AdvanceTurn`).
4. **Bổ sung Unit Test thực chất (TASK 05):**
   - `UT_TV1_30`, `UT_TV1_31`: kiểm thử đa hình & khả năng thay thế Liskov (LSP) qua `CustomPolymorphicElementCard` / `CustomPolymorphicCompoundCard`.
   - `UT_TV1_32`, `UT_TV1_33`: kiểm thử biên `SynthesisResolver` và bất biến rollback nguyên tử của `ExecuteAtomic`.
   - `UT_TV1_34`, `UT_TV1_35`: kiểm thử cộng thưởng ngữ cảnh `HCl` (+200 ATK), `Flo` (+100 ATK khi đánh thế Thủ), kết thúc trận khi LP về 0, đầy đủ các pha `TurnPhaseState`, khóa `Finished`, và idempotency theo `ActionId`.

---

## 2. Bảng Truy vết Commit – Nhiệm vụ – Kiểm thử

| Commit | Nhiệm vụ | File chính | Test | Kết quả |
|---|---|---|---|---|
| `36bb406` (`36bb406d1020325fcc157e1ff64d3c66ad1b5c38`) | Refactor đa hình `CardDefinition` & loại bỏ downcast ở các Resolver | `CardDefinition.cs`, `CardSubclasses.cs`, `SynthesisResolver.cs`, `CombatResolver.cs`, `EffectResolver.cs`, `PlayerMatchState.cs`, `QuestionResolver.cs`, `RuleEngine.cs` | `dotnet build` & `dotnet test` (42 Core + 5 App + 15 Integration = 62 tests) | PASS |
| `79762f5` (`79762f5416acaa3a39cc4608d1378a8ffb704fc4`) | Kiểm thử đa hình các họ thẻ & tương thích LSP qua Resolver | `tests/ChemistryCardGame.Core.Tests/Tv1GameplayUnitTests.cs` (`UT_TV1_30`, `UT_TV1_31`) | `dotnet build` & `dotnet test` (44 Core + 5 App + 15 Integration = 64 tests) | PASS |
| `f456904` (`f4569044dc54f53623051dee311e5d02d9da94ac`) | Củng cố kiểm định `SynthesisResolver` & bảo vệ rollback `ExecuteAtomic` | `src/ChemistryCardGame.Core/Gameplay/SynthesisResolver.cs`, `tests/ChemistryCardGame.Core.Tests/Tv1GameplayUnitTests.cs` (`UT_TV1_32`, `UT_TV1_33`) | `dotnet build` & `dotnet test` (46 Core + 5 App + 15 Integration = 66 tests) | PASS |
| `78c7b53` (`78c7b53b94b033ed54c8061f4799a299a9d69ea4`) | Bổ sung `EndPhaseState`, khóa `Finished`, guard lượt đầu & test hồi quy Combat/State | `CombatResolver.cs`, `TurnPhaseState.cs`, `Tv1GameplayUnitTests.cs` (`UT_TV1_34`, `UT_TV1_35`) | `dotnet build` & `dotnet test` (48 Core + 5 App + 15 Integration = 68 tests) | PASS |
| *(Commit tài liệu hiện tại — xem `git log HEAD`)* | Đồng bộ UML, ma trận truy vết & hồ sơ đóng góp TV1 | `docs/UML/ClassDiagram.puml`, `docs/UML/State_TurnPhase.puml`, `docs/TEST_TRACEABILITY_MATRIX.csv`, `docs/TEAM_WORK_SPLIT.md`, `docs/GIT_CONTRIBUTION_AUDIT.md`, `docs/TV1_GIT_WORK_REPORT.md` | `git diff --check` & `dotnet test` toàn solution (68 tests) | PASS |

---

## 3. Trạng thái Push, Pull Request & Review Chéo

- **Nhánh:** `feature/tv1-gameplay-improvements` (tách từ `main` `4c8ba89`).
- **Pull Request:** Dự kiến tạo PR từ `feature/tv1-gameplay-improvements` -> `main` sau khi hoàn tất đẩy nhánh lên `origin`.
- **Kết quả Review:** Chưa thực hiện (cần giao **TV2 – Hoàng Thị Thanh Thúy** review độc lập trước khi merge; không tự ghi nhận review).
- **Quy tắc minh bạch lịch sử:** Toàn bộ commit cũ thuộc `thanhthuy35608-boop` (12 commits) và `Hoang Thanh Thuy` (1 commit) được giữ nguyên vẹn tác giả và timestamp; chỉ các commit mới thuộc phần việc TV1 mang danh tính `ptt28042006-droid <ptt28042006@gmail.com>`.

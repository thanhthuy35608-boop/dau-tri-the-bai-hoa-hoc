# BÁO CÁO KẾT QUẢ CÔNG VIỆC GIT CỦA TV1 (`docs/TV1_GIT_WORK_REPORT.md`)

**Dự án:** MI4090 – Nhóm 14 – Mind Duel V3.2 (`dau-tri-the-bai-hoa-hoc`)  
**Thành viên thực hiện:** TV1 – Phạm Thanh Tú (`ptt28042006-droid <ptt28042006@gmail.com>`)  
**Phiên bản đối chiếu nền:** `main` tại commit `4c8ba895a2efa23526816a805f27e082e1a04baa` (`4c8ba89`)

---

## 1. Trạng thái Repository trước khi làm

- Remote `origin`: `https://github.com/thanhthuy35608-boop/dau-tri-the-bai-hoa-hoc.git`
- Nhánh gốc: `main` ở commit `4c8ba89` (*chore: sync HC22-037 500-question metadata and update TEST_REPORT/BUG_LOG to 250 cards & 62 tests*).
- Lịch sử tác giả trước khi tách nhánh (`git shortlog -sn --all`):
  - `12 thanhthuy35608-boop`
  - `1 Hoang Thanh Thuy`
- Working tree sạch trên clone chuẩn trước khi tạo nhánh `feature/tv1-gameplay-improvements`.

## 2. Danh tính Git đã xác nhận

- `git config user.name`: `ptt28042006-droid`
- `git config user.email`: `ptt28042006@gmail.com`
- Không chỉnh sửa hay viết lại tác giả/timestamp của bất kỳ commit cũ nào.

## 3. Các nhiệm vụ đã thực hiện

- **TASK 01 – Refactor đa hình `CardDefinition`:** Bổ sung hợp đồng ảo trên lớp cơ sở `CardDefinition`, hiện thực ở các lớp con tương ứng và gỡ bỏ toàn bộ phép kiểm tra/ép kiểu cụ thể (`is ElementCard`, `is CompoundCard`, `is SpellCard`, `is TrapCard`, `is ChallengeCard`) trong `SynthesisResolver`, `CombatResolver`, `EffectResolver`, `PlayerMatchState`, `QuestionResolver`, `RuleEngine`.
- **TASK 02 – Củng cố `SynthesisResolver`:** Siết kiểm tra công thức (`ParseChemicalFormula`), chống trùng `InstanceId` và sai loại nguyên liệu (`ValidateAndPlan`), đảm bảo kiểm tra đủ điều kiện trước khi tiêu hao nguyên liệu/thay đổi cờ nhiệt độ trong `ExecuteAtomic`.
- **TASK 03 – Rà soát & kiểm thử hồi quy `CombatResolver`:** Siết guard `turnNumber <= 1` ở `ResolveAttack`, bổ sung test hồi quy cho `HCl` (+200 ATK với kim loại), `Flo` (+100 ATK khi đánh thế Thủ), phản sát thương và điều kiện kết thúc trận khi LP về `0`.
- **TASK 04 – Hoàn thiện `TurnPhaseState` & `TurnManager`:** Bổ sung `EndPhaseState` trong `TurnPhaseStateFactory` và chặn mọi chuyển pha sau khi trận đã đạt `TurnPhase.Finished`; bổ sung kiểm thử chuyển pha đầy đủ, `DiscardPending`, `ChallengePending`, `Finished` và `ActionId`.
- **TASK 05 – Hoàn thiện Unit Test & đồng bộ tài liệu TV1:** Bổ sung 6 ca Unit Test mới (`UT_TV1_30` đến `UT_TV1_35`) theo chuẩn AAA, cập nhật UML (`ClassDiagram.puml`, `State_TurnPhase.puml`), `TEST_TRACEABILITY_MATRIX.csv`, `TEAM_WORK_SPLIT.md`, `GIT_CONTRIBUTION_AUDIT.md`, và báo cáo này.

## 4. Các file đã thay đổi (Chỉ trong phạm vi TV1)

- **Gameplay Core (`src/ChemistryCardGame.Core`):**
  - `Cards/CardDefinition.cs`
  - `Cards/CardSubclasses.cs`
  - `Gameplay/SynthesisResolver.cs`
  - `Gameplay/CombatResolver.cs`
  - `Gameplay/EffectResolver.cs`
  - `Gameplay/PlayerMatchState.cs`
  - `Gameplay/QuestionResolver.cs`
  - `Gameplay/RuleEngine.cs`
  - `Gameplay/TurnPhaseState.cs`
- **Unit Tests (`tests/ChemistryCardGame.Core.Tests`):**
  - `Tv1GameplayUnitTests.cs` (bổ sung `CustomPolymorphicElementCard`, `CustomPolymorphicCompoundCard`, `UT_TV1_30`..`UT_TV1_35`)
- **Tài liệu & UML (`docs/`):**
  - `docs/UML/ClassDiagram.puml`
  - `docs/UML/State_TurnPhase.puml`
  - `docs/TEST_TRACEABILITY_MATRIX.csv`
  - `docs/TEAM_WORK_SPLIT.md`
  - `docs/GIT_CONTRIBUTION_AUDIT.md`
  - `docs/TV1_GIT_WORK_REPORT.md`

## 5. Các commit mới thực tế trên nhánh `feature/tv1-gameplay-improvements`

1. `36bb406d1020325fcc157e1ff64d3c66ad1b5c38` — `refactor(core): replace unnecessary CardDefinition downcasting with polymorphic contracts`
2. `79762f5416acaa3a39cc4608d1378a8ffb704fc4` — `test(core): add polymorphic card behavior tests`
3. `f4569044dc54f53623051dee311e5d02d9da94ac` — `fix(gameplay): strengthen synthesis validation and atomic rollback`
4. `78c7b53b94b033ed54c8061f4799a299a9d69ea4` — `test(gameplay): expand combat and turn state regression coverage`
5. *(Commit tài liệu docs hiện tại — xem `git log HEAD`)* — `docs(gameplay): synchronize gameplay design and implementation`

## 6. Kết quả Build

- Lệnh kiểm tra: `dotnet build ChemistryCardGame.sln --no-restore --nologo`
- Kết quả: **Build succeeded — 0 Warning(s), 0 Error(s)** qua toàn bộ 8 project trong solution (`Contracts`, `Core`, `Application`, `Infrastructure`, `WebApi`, `Core.Tests`, `Application.Tests`, `IntegrationTests`).
- Lưu ý môi trường mạng: Do proxy/chứng chỉ TLS trên máy hiện tại chặn restore trực tuyến tới `api.nuget.org`, các bước kiểm tra build/test sử dụng bộ NuGet cache offline đã restore sẵn và cờ `--no-restore`; không có file build (`bin/`, `obj/`) bị đưa vào Git.

## 7. Kết quả Test

- Lệnh kiểm tra: `dotnet test ChemistryCardGame.sln --no-restore --nologo -v minimal`
- Kết quả toàn solution sau các thay đổi code & test:
  - `ChemistryCardGame.Core.Tests`: **48 Passed, 0 Failed, 0 Skipped** (tăng +6 test mới từ mức nền 42)
  - `ChemistryCardGame.Application.Tests`: **5 Passed, 0 Failed, 0 Skipped**
  - `ChemistryCardGame.IntegrationTests`: **15 Passed, 0 Failed, 0 Skipped**
  - **Tổng cộng:** **68 Passed, 0 Failed, 0 Skipped**

## 8. PR và Review

- Nhánh làm việc: `feature/tv1-gameplay-improvements`.
- Việc tạo Pull Request lên `main` phụ thuộc vào kết quả `git push -u origin feature/tv1-gameplay-improvements` và quyền collaborator/xác thực tài khoản GitHub của TV1 trên remote `thanhthuy35608-boop/dau-tri-the-bai-hoa-hoc`.
- Review chéo bởi TV2 (`Hoàng Thị Thanh Thúy`): **Chưa thực hiện** (chỉ ghi nhận sau khi TV2 trực tiếp review trên Pull Request).

## 9. Các phần việc còn tồn tại

- Đẩy nhánh lên remote (nếu chưa có quyền collaborator trên repo đích thì cần TV2 cấp quyền hoặc TV1 đẩy từ fork rồi mở PR) và chờ TV2 review độc lập trước khi merge vào `main`.
- Xuất lại các file `.svg` từ PlantUML (nếu nhóm muốn cập nhật hình ảnh tĩnh từ `ClassDiagram.puml` và `State_TurnPhase.puml` bằng công cụ PlantUML).
- Trong đợt nâng cấp này chưa thay đổi giao diện React (`MatchArenaPage`, `SynthesisModal`, `ChallengeQuestionModal`) vì phần Frontend đã chạy ổn định và trọng tâm kỹ thuật nằm ở Gameplay Core, đa hình, bất biến trạng thái và Unit Test.

## 10. Đánh giá đóng góp của TV1

- Các commit đều là đơn vị công việc kỹ thuật thực chất, tách bạch rõ giữa refactor kiến trúc OOP (đa hình, LSP), củng cố bất biến thuật toán (Atomic Synthesis), bảo vệ máy trạng thái (`TurnPhaseState`/`Finished`), kiểm thử hồi quy, và đồng bộ tài liệu truy vết.
- Toàn bộ thay đổi nằm gọn trong phạm vi sở hữu của TV1, không đụng chạm hoặc ghi đè phần việc của TV2, giữ 100% tính nguyên vẹn lịch sử commit cũ và đạt 68/68 automated tests PASS.

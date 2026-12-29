# Phân công nhóm & Kiểm toán Git — ChessAI (MI4090)

## 1. Số liệu lịch sử Git thực tế (kiểm chứng từ GitHub API)

Repository: `https://github.com/pnkhuong8a-source/ChessAI_Nhom80` (nhánh chính: `master`)

| Tài khoản GitHub | Số commit | Tỷ lệ đóng góp | Đánh giá định mức (40%–60%) |
|---|---:|---:|---|
| `thuuyen241206-maker` (`tu`) | **42** | **55.3%** | **ĐẠT** |
| `pnkhuong8a-source` (`PNK`) | **34** | **44.7%** | **ĐẠT** |
| **Tổng cộng** | **76** | **100%** | **Đạt chuẩn ≥ 24 commits** |

Các commit / PR gần nhất trên `master`:
- `901b904` (2026-12-29, `pnkhuong8a-source`): `Them lop gia dem so lan luu tai khoan` (`CountingAccountRepository`, `TwoMatches_SaveAccountTwice`, **223/223 PASS**)
- `349dbb5` (2026-12-29, `PNK`): `dọn file`
- `469a955` (2026-12-29, `tu`): `Sửa lỗi áp dụng quyền nhập thành từ FEN (BUG-25) và thêm 7 test hồi quy`
- `c71e40c` (2026-12-29, `tu`): `Them lop BrokenAISolver va sua mo ta the bai`
- `5b8d8aa` (2026-12-28, `PNK`): `Merge pull request #2 from pnkhuong8a-source/fix/audit-improvements`
- `325551f` (2026-12-27, `PNK`): `Merge pull request #1 from pnkhuong8a-source/fix/audit-improvements`

> Để lưu phụ lục chi tiết `git blame` / `git log --stat`, hai bạn có thể chạy thêm từ máy có repository gốc:
> ```bash
> git shortlog -sn --no-merges > Evidence/git_shortlog.txt
> git log --stat -n 30 > Evidence/git_log_audit.txt
> ```

## 2. Ranh giới mô-đun đề xuất cho 02 thành viên (TV1 – TV2)

> *Lưu ý:* Nhóm xác nhận lại MSSV, họ tên đầy đủ và phân công chi tiết theo `git blame` thực tế trước khi in nộp.

| Thành viên | Phân hệ phụ trách | Class / Method chính | Use Case | Thuật toán thực chất | Test đại diện |
|---|---|---|---|---|---|
| **TV1** | Luật cờ vua, Command, AI & Hiệu năng | `BoardState`, `RuleEngine`, `MoveCommand`, `IAISolver`, `AISolver`, `HeuristicEvaluator`, `BotMoveSelector`, `PieceFactory`, `ChessPiece` (6 lớp con) | UC-03 (phần AI), UC-04, UC-05, UC-08 (phần phân tích) | (1) Minimax + Alpha-Beta + Quiescence + Null-Move + Iterative Deepening; (2) Heuristic PST + cấu trúc Tốt/Passed Pawn; (3) `IsSquareAttacked` đảo chiều | `AISolverTests`, `BoardAndRuleTests`, `DrawAndCastlingTests`, `P0RegressionTests` (phần AI/FEN/BoardState) |
| **TV2** | Hệ thống 52 thẻ, Dữ liệu JSON, Save/Load & Hồ sơ | `ArcadeCardEngine`, `TacticalCardCatalog`, `CardEffects`, `CardEffect` (10 lớp con), `GameSaveValidator`, `JsonSaveStorage`, `Json*Repository`, `AtomicFileWriter`, `BrokenFileBackup`, `MatchRecordService`, `JsonSettings` | UC-01, UC-02, UC-03 (phần UI/tiến độ), UC-06, UC-07, UC-08 (phần biên bản) | (1) Card Scoring & Bot Card Activation (`ShouldBotHoldCardForBetterMoment`); (2) Save Replay Validation & Atomic Persistence; (3) PBKDF2-SHA256 Password Hashing | `CardEffectTests`, `CardBugTests`, `SaveMatchTests`, `SaveFileBugTests`, `RepositoryTests`, `MatchRecordServiceTests` (kể cả `CountingAccountRepository`), `GameDataTests`, `P0RegressionTests` (phần Save/Card) |

# Phân công nhóm & Kiểm toán Git — ChessAI (MI4090)

## 1. Cảnh báo về hồ sơ Git trong gói ZIP
File ZIP đầu vào (`ChessAI_Nhom80-master.zip`) là bản tải source từ GitHub nên **không chứa thư mục `.git`**. Do đó không thể tự động kiểm chứng:
- Tổng số commit (`≥ 24` commits thực chất).
- Độ trải thời gian (`≥ 3` tuần).
- Tỷ lệ đóng góp thực tế (`git shortlog -sn --no-merges`, `git blame` mục tiêu `40%–60%`).

**Hướng dẫn bổ sung hợp lệ trước khi bảo vệ:**
Từ máy chứa repository Git gốc, chạy các lệnh sau và đính kèm kết quả vào báo cáo/phụ lục (tuyệt đối không làm giả lịch sử hay sửa timestamp):

```bash
git status
git shortlog -sn --no-merges
git log --stat --since="4 weeks ago" > docs/git-history.txt
git log --oneline -n 40
```

## 2. Ranh giới mô-đun đề xuất cho 02 thành viên (TV1 – TV2)

> *Lưu ý:* Bảng này phản ánh ranh giới kỹ thuật sạch để nhóm đối chiếu và xác nhận lại theo `git blame` thực tế.

| Thành viên | Phân hệ phụ trách | Class / Method chính | Use Case | Thuật toán thực chất | Test đại diện |
|---|---|---|---|---|---|
| **TV1** | Luật cờ vua, Command, AI & Hiệu năng | `BoardState`, `RuleEngine`, `MoveCommand`, `IAISolver`, `AISolver`, `HeuristicEvaluator`, `BotMoveSelector`, `PieceFactory`, `ChessPiece` (6 lớp con) | UC-03 (phần AI), UC-04, UC-05, UC-08 (phần phân tích) | (1) Minimax + Alpha-Beta + Quiescence + Null-Move + Iterative Deepening; (2) Heuristic PST + cấu trúc Tốt/Passed Pawn; (3) `IsSquareAttacked` đảo chiều | `AISolverTests`, `BoardAndRuleTests`, `DrawAndCastlingTests`, `P0RegressionTests` (phần AI/FEN/BoardState) |
| **TV2** | Hệ thống 52 thẻ, Dữ liệu JSON, Save/Load & Hồ sơ | `ArcadeCardEngine`, `TacticalCardCatalog`, `CardEffects`, `CardEffect` (10 lớp con), `GameSaveValidator`, `JsonSaveStorage`, `Json*Repository`, `AtomicFileWriter`, `BrokenFileBackup`, `MatchRecordService`, `JsonSettings` | UC-01, UC-02, UC-03 (phần UI/tiến độ), UC-06, UC-07, UC-08 (phần biên bản) | (1) Card Scoring & Bot Card Activation (`ShouldBotHoldCardForBetterMoment`); (2) Save Replay Validation & Atomic Persistence; (3) PBKDF2-SHA256 Password Hashing | `CardEffectTests`, `CardBugTests`, `SaveMatchTests`, `SaveFileBugTests`, `RepositoryTests`, `MatchRecordServiceTests`, `GameDataTests`, `P0RegressionTests` (phần Save/Card) |

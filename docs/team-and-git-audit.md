# Phân công nhóm & Kiểm toán Git — ChessAI (MI4090)

## 1. Số liệu lịch sử Git thực tế (kiểm chứng từ GitHub API)

Repository: `https://github.com/pnkhuong8a-source/ChessAI_Nhom80` (nhánh chính: `master`)

Số liệu tính đến commit `6d9a3f9` (80 commit, chưa kể các commit cập nhật tài liệu sau đó).

**Số commit**

| Thành viên | Tài khoản | Tất cả commit | Không tính merge |
|---|---|---:|---:|
| TV1: Nguyễn Phạm Thu Uyên | `thuuyen241206-maker` (`tu`) | 42 (52,5%) | 40 |
| TV2: Phạm Ngọc Khương | `pnkhuong8a-source` (`PNK`) | 38 (47,5%) | 35 |
| **Tổng cộng** | | **80** | **75** |

**Tỉ lệ dòng code** (theo `git blame`, dùng để xét định mức 40%–60%)

| Phạm vi | TV1 | TV2 | Trong mức 40%–60% |
|---|---:|---:|---|
| Code logic (`Core`, `Data`, `Tests`) | **42,2%** | **57,8%** | **ĐẠT** |
| Code giao diện (`App`) | khoảng 22% | khoảng 78% | Ghi để tham khảo |

## 2. Ranh giới mô-đun 02 thành viên (TV1 – TV2)


| Thành viên | Phân hệ phụ trách | Class / Method chính | Use Case | Thuật toán thực chất | Test đại diện |
|---|---|---|---|---|---|
| **TV1**: Nguyễn Phạm Thu Uyên | Thẻ bài, thuật toán AI, đồng hồ, đọc cấu hình | `CardEffect` (10 lớp con), `AISolver`, `HeuristicEvaluator`, `ChessClock`, `PlayerState`, `JsonGameData`, `JsonSettings`, `BrokenFileBackup` | UC-03, UC-05, UC-06, UC-07, UC-11, UC-12 | (1) Minimax + Alpha-Beta; (2) Hàm đánh giá thế cờ | `AISolverTests`, `CardEffectTests`, `CardBugTests`, `ChessClockTests`, `DrawAndCastlingTests`, `SaveMatchTests`, `GameDataTests` |
| **TV2**: Phạm Ngọc Khương | Bàn cờ, luật cờ, chọn nước cho bot, tài khoản, lưu trữ | `BoardState`, `ChessPiece` (6 lớp con), `RuleEngine`, `MoveCommand`, `BotMoveSelector`, `TacticalCardCatalog`, `GameSaveValidator`, `JsonSaveStorage`, `Json*Repository`, `AtomicFileWriter` | UC-01, UC-02, UC-04, UC-08, UC-09, UC-10 | (1) Kiểm tra file lưu bằng cách đi lại ván; (2) Chọn nước cho bot theo cấp | `P0RegressionTests`, `RepositoryTests`, `MultiSaveTests`, `AuditFixTests`, `DataPathsAndStatsTests` |

Mỗi phần ghi cho người viết chính. Các file có cả hai người cùng sửa nhiều là `AISolver`, `RuleEngine`, `ArcadeCardEngine` và `GameView`.

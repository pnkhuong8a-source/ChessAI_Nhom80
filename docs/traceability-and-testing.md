# Ma trận Truy vết, Bảng Cân bằng AI & Kịch bản Kiểm thử

---

## 1. Ma trận Truy vết (Requirement → Use Case → UML → Code → Test Case)

| Req ID | Yêu cầu | UC | UML / Pattern | File / Class / Method chính | Test xác nhận |
|---|---|---|---|---|---|
| REQ-01 | Đăng ký / đăng nhập / ghi nhớ an toàn không lưu mật khẩu | UC-01 | `IAccountRepository` (Repository) | `JsonAccountRepository.Register/Authenticate/SaveRemembered` | `RepositoryTests`, `SaveFileBugTests.RememberLogin_DoesNotSavePassword`, `AuditFixTests.SaveRemembered_UsesAtomicWrite_AndDoesNotStorePassword` |
| REQ-02 | Cập nhật hồ sơ & ghi nhận kết quả qua interface hẹp (ISP) | UC-02 | `IAccountWriter` (ISP) | `MatchRecordService.BuildAndRecordMatch`, `IAccountWriter` | `MatchRecordServiceTests` (dùng `FakeAccountRepository : IAccountWriter`) |
| REQ-03 | Đầy đủ luật cờ vua biên (Nhập thành, En Passant, Phong cấp, 50 nước, Lặp 3 lần, Thiếu quân) | UC-04 | `BoardState`, `RuleEngine`, `MoveCommand` (Command) | `RuleEngine.GetValidMovesForColor`, `RuleEngine.IsDrawRule`, `BoardState.IsThreefoldRepetition` | `BoardAndRuleTests`, `DrawAndCastlingTests`, `CardBugTests.EnPassant_NotAllowed_WhenPawnWasRemovedByCard` |
| REQ-04 | Kiểm tra chặt chuỗi FEN khi nạp bàn cờ | UC-04 | `PieceFactory` (Simple Factory) | `PieceFactory.CreateBoardFromFen` | `SaveFileBugTests.Fen_WrongRowLength_Throws`, `P0RegressionTests.PieceFactory_CreateBoardFromFen_InvalidFen_Throws` |
| REQ-05 | AI Minimax + Alpha-Beta + Null-Move đồng bộ + Check Extension có giới hạn + Quiescence | UC-05 | `IAISolver` (DIP), `AISolver` | `AISolver.FindBestMove/FindBestMoveTimed/Minimax`, `BoardState.ApplyNullMove/UndoNullMove` | `AISolverTests`, `AuditFixTests.AISolver_*`, `P0RegressionTests.BoardState_ApplyAndUndoNullMove_*`, `AISolver_DeepCheckChain_*`, `AISolver_FindBestMoveTimed_RespectsCancellationToken` |
| REQ-06 | Bot 10 cấp tách biệt bằng JSON và nhận `IAISolver` qua tham số | UC-03, UC-05 | `BotMoveSelector`, `IAISolver` | `BotMoveSelector.SelectBotMove/UseLevels`, `bot_levels.json` | `GameDataTests.UseLevels_BadTable_Throws`, `P0RegressionTests.BotMoveSelector_AcceptsIAISolverInterface_WorksWithFake` |
| REQ-07 | Hệ thống 52 thẻ chiến thuật (16 mẫu, 4 cấp) & bảo vệ bất biến trong `Use()` | UC-06 | `CardEffect` (Strategy), `ArcadeCardEngine` | `TacticalCardCatalog.UseCards/Build52CardDeck`, `Cards/*.cs` | `CardEffectTests`, `CardBugTests`, `GameDataTests`, `P0RegressionTests.*Effect*`, `TacticalCardCatalog_UseCards_InvalidTier_Throws` |
| REQ-08 | Save/Load nguyên tử, sao lưu file hỏng & kiểm tra toàn vẹn trước khi mở `GameView` | UC-07 | `ISaveStorage`, `GameSaveValidator` | `JsonSaveStorage`, `AtomicFileWriter`, `BrokenFileBackup`, `GameSaveValidator.Validate` | `SaveMatchTests`, `SaveFileBugTests`, `AuditFixTests.AtomicFileWriter_*`, `P0RegressionTests.GameSaveValidator_*` |
| REQ-09 | Không crash khi đóng màn hình lúc AI đang tính bất đồng bộ | UC-05, UC-08 | `CancellationTokenSource` + `IsDisposed` guard | `GameView.BtnHint_Click`, `GameView.ExecuteSingleBotMoveAsync`, `GameView.Analysis.BtnAnaBestMove_Click` | `P0RegressionTests.AISolver_FindBestMoveTimed_RespectsCancellationToken` + kiểm thử thủ công Windows |
| REQ-10 | Gợi ý nước đi dừng được khi hủy | UC-09 | `IAISolver` | `GameView.BtnHint_Click`, `AISolver.FindBestMoveTimed` | `P0RegressionTests.AISolver_FindBestMoveTimed_RespectsCancellationToken` |
| REQ-11 | Đi lại đúng thế cờ, trừ sao đúng | UC-10 | `BoardState` | `BoardState`, `JsonPracticeProgressRepository` | `BoardAndRuleTests` (`Test08_ApplyThenUndo…`), `RepositoryTests` |
| REQ-12 | Tạm dừng thì đồng hồ dừng | UC-11 | `ChessClock` | `GameView`, `ChessClock` | Không có test tự động, kiểm bằng chơi thử |
| REQ-13 | Kết quả ván ghi đúng một lần | UC-12 | `MatchRecordService` | `MatchRecordService.BuildAndRecordMatch` | `MatchRecordServiceTests` |

---

## 2. Bảng Cân bằng 10 cấp độ Bot AI (`ChessGame.App/Levels/bot_levels.json`)

| Cấp | Tên hiển thị | Depth | ThinkMs | Mistake % | MaxLoss (cp) | Đặc điểm hành vi thực tế |
|---:|---|---:|---:|---:|---:|---|
| 1 | Tập Sự | 1 | 0 | 60% | 600 | Người mới, thường xuyên đi sai lớn (≤ 6 Tốt) |
| 2 | Tập Sự Cao Cấp | 1 | 0 | 45% | 400 | Bớt bỏ quân trực tiếp hơn cấp 1 |
| 3 | Người Chơi Mới | 1 | 0 | 35% | 300 | Biết bắt quân cơ bản, còn sót chiến thuật |
| 4 | Nghiệp Dư | 2 | 0 | 30% | 250 | Nhìn trước 1 cặp nước, phản ứng với đe dọa trực tiếp |
| 5 | Bán Chuyên | 2 | 0 | 20% | 160 | Giữ thế ổn định hơn, ít sai nặng |
| 6 | Kỳ Thủ CLB | 3 | 0 | 15% | 120 | Có tính toán chiến thuật ngắn 3 nửa nước |
| 7 | Kiện Tướng FIDE | 5 | 800 | 4% | 50 | Iterative Deepening 0.8s, hiếm khi đi kém |
| 8 | Kiện Tướng Quốc Tế | 8 | 1500 | 0% | 0 | Iterative Deepening 1.5s, luôn chọn nước tối ưu |
| 9 | Đại Kiện Tướng | 12 | 3500 | 0% | 0 | Chỉ dùng sách khai cuộc ở nước đầu tiên |
| 10 | Siêu AI Vô Địch | 30 | 7000 | 0% | 0 | Tìm kiếm sâu nhất trong giới hạn 7s |

---

## 3. Lệnh kiểm chứng trên Windows (.NET 10 SDK)

```powershell
dotnet --info
dotnet restore ChessAI.slnx
dotnet build ChessAI.slnx -c Release
dotnet test ChessAI.slnx -c Release --no-build
```

## 4. Kết quả kiểm chứng Mutation / Fault-Injection (8 lỗi tiêm vào)

| # | Lỗi tiêm vào | Test phát hiện | Số ca đỏ |
|---:|---|---|---:|
| 1 | Luật 50 nước: đổi `>= 100` thành `> 100` | `DrawAndCastlingTests.FiftyMoveRule_IsDraw_OnlyAfter100HalfMoves` | 1 |
| 2 | Thẻ dời quân không đánh dấu đã đi (`HasMoved`) | `CardBugTests.Castling_NotAllowed_AfterCardMovedRooks` | 1 |
| 3 | Bỏ kiểm tra dấu ngăn trong sự kiện thẻ (`GameSaveValidator`) | `P0RegressionTests.GameSaveValidator_MalformedEvent_ThrowsSaveCorruptedException` | 1 |
| 4 | AI coi chiếu hết là hòa | `AISolverTests.Test01`, `Test02`, `Test07`, `Test12` | 4 |
| 5 | Bắt tốt qua đường không xét màu quân | `BoardAndRuleTests.Test27_EnPassant_CannotCaptureOwnPawn_AfterExtraTurn` | 1 |
| 6 | Cho phép đồng hồ Trắng âm | `ChessClockTests.Tick_ReportsTimeoutExactlyAtZeroAndNeverGoesNegative` | 1 |
| 7 | Dùng thẻ không đặt lại bộ đếm 50 nước | `DrawAndCastlingTests.Card_RestartsFiftyMoveCount` | 2 |
| 8 | Mật khẩu nào cũng đúng | `RepositoryTests.AccountRepository_WrongPasswordAndNotFound_ReturnsProperStatus` | 1 |

> Cả **8/8** lỗi tiêm vào đều bị phát hiện. Ở các lỗi 1, 2, 3, 5, 6, 8 chỉ đúng một ca đỏ, giúp xác định ngay luật hoặc ràng buộc bị hỏng. Khôi phục code gốc ngay sau mỗi phép thử và chạy lại `dotnet test` xác nhận xanh **223/223**.

---

## 5. Bảng Playtest 15 ca

| # | Người test | Màn hình / Chế độ | Các bước chính | Kết quả mong đợi | Đạt / Không đạt |
|---|---|---|---|---|---|
| 1 | TV1 | Login/Register | Đăng ký tài khoản mới rồi đăng nhập | Vào được sảnh | Đạt |
| 2 | TV1 | Remember Login | Chọn ghi nhớ, thoát, mở lại | Điền sẵn tên, file ghi nhớ không có mật khẩu | Đạt |
| 3 | TV1 | Profile & Audio | Đổi ảnh đại diện, tắt nhạc, mở lại game | Giữ nguyên cả hai | Đạt |
| 4 | TV2 | Đấu 1vs1 | Thử nhập thành khi bị chiếu, khi ô đi qua bị tấn công | Bị chặn, trường hợp hợp lệ thì đi được | Đạt |
| 5 | TV2 | Đấu 1vs1 | Bắt tốt qua đường ngay và sau khi để qua một lượt | Ngay thì được, để qua lượt thì mất quyền | Đạt |
| 6 | TV2 | Đấu 1vs1 | Phong cấp lần lượt ra 4 loại quân | Đúng quân đã chọn | Đạt |
| 7 | TV2 | Hòa 3 lần / 50 nước | Lặp lại một thế cờ 3 lần | Ván kết thúc hòa | Đạt |
| 8 | TV2 | Phân tích sau trận | Phân tích sau trận, lùi tiến từng nước, tìm nước tốt nhất | Bàn cờ khớp biên bản, có ô gợi ý | Đạt |
| 9 | TV1 | Arcade 52 thẻ | Dùng Bước Nhảy Linh Hoạt khi Tốt Trắng ở hàng 6 | Tốt đó không được khoanh | Đạt |
| 10 | TV1 | Arcade 52 thẻ | Dùng Dịch Chuyển Hoàng Gia rồi thử nhập thành | Đổi chỗ được, không nhập thành được nữa | Đạt |
| 11 | TV1 | Arcade 52 thẻ | Dùng Hoán Đổi Vị Trí để đưa Tốt lên hàng cuối | Không chọn được | Đạt |
| 12 | TV1 | Save/Load hỏng | Sửa `e2e4` thành `e2e5` trong file lưu rồi chơi tiếp | Báo lỗi, không thoát game | Đạt |
| 13 | TV1 | Save/Load Arcade | Dùng một thẻ, rời trận, tắt game, chơi tiếp | Đúng bàn cờ, thẻ, quân đã ăn, đồng hồ | Đạt |
| 14 | TV2 | Đấu AI cấp 10 | Rời trận khi bot cấp 10 đang nghĩ | Về màn chọn bot, không lỗi | Đạt |
| 15 | TV2 | Gợi ý AI | Bấm gợi ý rồi rời màn hình ngay | Không lỗi | Đạt |

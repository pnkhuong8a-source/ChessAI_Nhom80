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

> *Khuyến nghị thực nghiệm trên Windows:* Sau khi chạy benchmark trên bộ thế cờ cố định, cân nhắc tăng cấp 3 lên `Depth = 2, MistakePercent = 50%` để phân tách rõ hơn giữa cấp 1–3.

---

## 3. Lệnh kiểm chứng trên Windows (.NET 10 SDK)

```powershell
dotnet --info
dotnet restore ChessAI.slnx
dotnet build ChessAI.slnx -c Release
dotnet test ChessAI.slnx -c Release --no-build
```

## 4. Kịch bản Mutation / Fault-Injection kiểm chứng Test (chạy trên Windows)

1. **Mutant 1 (Luật 50 nước):** Đổi `board.HalfMoveClock >= 100` → `> 100` trong `RuleEngine.IsDrawRule` → kỳ vọng `DrawAndCastlingTests` **FAIL**.
2. **Mutant 2 (Bảo vệ Vua ở thẻ bài):** Tạm bỏ kiểm tra `!CanTarget(board, me, target)` trong `DestroyEffect.Use` → kỳ vọng `P0RegressionTests.DestroyEffect_DirectUseOnKing_FailsAndPreservesKing` **FAIL**.
3. **Mutant 3 (Save hỏng):** Tạm bỏ `if (sepIndex <= 0)` trong `GameSaveValidator.ParseCardEvent` → kỳ vọng `P0RegressionTests.GameSaveValidator_MalformedEvent_ThrowsSaveCorruptedException` **FAIL**.
4. **Mutant 4 (RoyalSwitch `HasMoved`):** Tạm bỏ `movedKing.HasMoved = true;` trong `RoyalSwitchEffect.Use` → kỳ vọng `P0RegressionTests.RoyalSwitchEffect_SetsHasMovedTrueOnBothKingAndRook` **FAIL**.

> Khôi phục lại code gốc ngay sau mỗi phép thử và chạy lại `dotnet test` xác nhận xanh 100%.

---

## 5. Mẫu Bảng Playtest chéo 15 ca (CHƯA THỰC HIỆN — TV1 & TV2 điền trên Windows)

| # | Người test | Màn hình / Chế độ | Các bước chính | Kết quả mong đợi | Kết quả thực tế | Đạt? |
|---|---|---|---|---|---|---|
| 1 | TV1 | Login/Register | Đăng ký tài khoản mới + đăng nhập | Tạo user trong `accounts.json`, vào Lobby | *(chưa chạy)* | — |
| 2 | TV1 | Remember Login | Tick "Ghi nhớ", thoát mở lại | Điền sẵn username, `remember_login.json` không chứa mật khẩu | *(chưa chạy)* | — |
| 3 | TV1 | Arcade 52 thẻ | Dùng `PawnSprint` từ hàng 6 | Không cho chọn ô đích hàng 8 | *(chưa chạy)* | — |
| 4 | TV1 | Arcade 52 thẻ | Dùng `RoyalSwitch` đổi Vua–Xe | Đổi chỗ thành công, không cho nhập thành sau đó | *(chưa chạy)* | — |
| 5 | TV1 | Arcade 52 thẻ | Dùng `AllySwap` với Tốt | Không cho đổi Tốt lên hàng 0/7 | *(chưa chạy)* | — |
| 6 | TV1 | Save/Load hỏng | Sửa nước đi `"e2e4"` thành `"e2e5"` trong JSON rồi nhấn Chơi tiếp | Báo lỗi thân thiện, không crash app | *(chưa chạy)* | — |
| 7 | TV1 | Save/Load Arcade | Dùng 1 thẻ → lưu → tắt mở lại → Chơi tiếp | Khôi phục đúng bàn cờ, thẻ đang giữ và quân đã ăn | *(chưa chạy)* | — |
| 8 | TV1 | Profile & Audio | Đổi avatar, tắt nhạc nền, khởi động lại | Giữ nguyên avatar và trạng thái âm thanh | *(chưa chạy)* | — |
| 9 | TV2 | Đấu 1vs1 | Nhập thành gần & xa hợp lệ/không hợp lệ | Chặn nhập thành khi bị chiếu hoặc đi qua ô bị chiếu | *(chưa chạy)* | — |
| 10 | TV2 | Đấu 1vs1 | Bắt Tốt qua đường (En Passant) ngay sau khi Tốt địch tiến 2 ô | Bắt hợp lệ; nếu để qua lượt thì mất quyền | *(chưa chạy)* | — |
| 11 | TV2 | Đấu 1vs1 | Phong cấp đủ 4 quân (Q/R/B/N) | Biến đúng loại quân được chọn | *(chưa chạy)* | — |
| 12 | TV2 | Đấu AI cấp 10 | Đi 1 nước, đóng `GameView` khi AI đang nghĩ | Hủy tác vụ nền sạch, không crash | *(chưa chạy)* | — |
| 13 | TV2 | Gợi ý AI | Nhấn "Gợi ý nước đi AI", rời màn hình ngay | Không ném lỗi `ObjectDisposedException` | *(chưa chạy)* | — |
| 14 | TV2 | Phân tích sau trận | Xem lại từng nước `< >`, nhấn phân tích thế cờ | Hiển thị đúng nước đi tối ưu | *(chưa chạy)* | — |
| 15 | TV2 | Hòa 3 lần / 50 nước | Lặp thế cờ 3 lần liên tiếp | Kết thúc ván với kết quả Hòa | *(chưa chạy)* | — |

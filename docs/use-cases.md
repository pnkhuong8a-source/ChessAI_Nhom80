# Đặc tả Use Case — ChessAI (Nhóm 02 thành viên, MI4090)

**12 Use Case** (`UC-01` → `UC-12`):
- **UC-01 → UC-03:** Chuẩn bị trước ván (tài khoản, hồ sơ/âm thanh, chọn chế độ & cấp bot).
- **UC-04 → UC-06:** Ba cách chơi chính (cờ hai người, đấu luyện với bot, đấu giải trí 52 thẻ).
- **UC-07 → UC-12:** Các chức năng dùng trong ván hoặc sau ván (lưu/chơi tiếp, xem lại & phân tích, gợi ý nước đi, đi lại nước trước, tạm dừng, xem kết quả & tái đấu).

Phân chia cân bằng giữa hai mảng kỹ thuật:
- **TV1 (Luật cờ, Command & AI):** `RuleEngine`, `BoardState`, `MoveCommand`, `AISolver`/`IAISolver`, `HeuristicEvaluator`, `BotMoveSelector`, `PieceFactory`.
- **TV2 (Arcade 52 thẻ, Dữ liệu JSON, Save/Load & Hồ sơ):** `ArcadeCardEngine`, `TacticalCardCatalog`, `CardEffect` hierarchy, `GameSaveValidator`, `Json*Repository`, `MatchRecordService`, `JsonSaveStorage`, `JsonSettings`.

---

## UC-01: Đăng ký, Đăng nhập & Ghi nhớ tài khoản
- **Actor:** Người chơi
- **Phân công đề xuất:** TV2
- **Tiền điều kiện:** Ứng dụng khởi động tại `LoginView` / `RegisterView`.
- **Luồng chính:**
  1. Người chơi nhập thông tin đăng ký hoặc tên đăng nhập/mật khẩu.
  2. `IAccountRepository.Register` mã hóa mật khẩu bằng PBKDF2-SHA256 (100.000 vòng) và lưu nguyên tử qua `AtomicFileWriter`.
  3. `IAccountRepository.Authenticate` xác thực mật khẩu (tự nâng cấp hash cũ nếu khớp) và trả `AuthStatus.Success`.
  4. Nếu chọn "Ghi nhớ", `SaveRemembered(username)` chỉ lưu `Username` (không lưu mật khẩu).
  5. `INavigator.LogIn(account)` chuyển sang `LobbyView`.
- **Luồng ngoại lệ:** Tài khoản trùng/không tồn tại/sai mật khẩu → hiển thị `ChessMessageBox`; file JSON hỏng → `BrokenFileBackup.Save()`.
- **Hậu điều kiện:** Tài khoản hợp lệ được nạp vào phiên làm việc hiện tại.
- **Lớp/Method chính:** `LoginView`, `RegisterView`, `IAccountRepository`, `JsonAccountRepository`, `AtomicFileWriter`, `BrokenFileBackup`.

## UC-02: Quản lý hồ sơ, Thống kê & Cài đặt âm thanh
- **Actor:** Người chơi
- **Phân công đề xuất:** TV2
- **Tiền điều kiện:** Đã đăng nhập.
- **Luồng chính:** Người chơi mở `ProfileView`, đổi tên hiển thị/quốc tịch/avatar (`AvatarPickerDialog`), xem thống kê thắng/thua/hòa và lịch sử trận; bật/tắt âm thanh/chỉnh âm lượng nhạc nền.
- **Luồng thay thế:** Không đăng nhập (Guest) vẫn xem được thông tin mặc định và chỉnh âm thanh cục bộ.
- **Luồng ngoại lệ:** Lỗi quyền ghi file → ghi `Debug.WriteLine`, không crash app.
- **Hậu điều kiện:** Hồ sơ lưu qua `IAccountWriter.UpdateAccount`; cấu hình âm thanh lưu tại `settings.json`.
- **Lớp/Method chính:** `ProfileView`, `AvatarPickerDialog`, `IAccountWriter`, `IMatchHistoryRepository`, `JsonSettings`, `AudioManager`.

## UC-03: Chọn chế độ chơi & Độ khó AI
- **Actor:** Người chơi
- **Phân công đề xuất:** TV1 (thông số 10 cấp bot & `BotPlaystylePersona`) + TV2 (giao diện chọn & nạp tiến độ sao)
- **Tiền điều kiện:** Đang ở `LobbyView`.
- **Luồng chính:** Người chơi chọn 1 trong 4 `GameMode`: `PracticeVsBot` (10 cấp từ `bot_levels.json`, hiển thị tiến độ 1–3 sao từ `IPracticeProgressRepository`), `StandardLocalPvP`, `ArcadeLocalRoom`, hoặc `ArcadeQuickBot`.
- **Luồng ngoại lệ:** File JSON cấu hình lỗi → `Program.cs` fallback về bộ mặc định an toàn.
- **Hậu điều kiện:** `MatchConfig` được truyền sang `INavigator.ShowGame(config)`.
- **Lớp/Method chính:** `LobbyView`, `BotSelectionView`, `CasualRoomView`, `MatchConfig`, `BotMoveSelector`, `JsonGameData`.

## UC-04: Chơi cờ tiêu chuẩn 1vs1 (cùng máy)
- **Actor:** Người chơi Trắng, Người chơi Đen
- **Phân công đề xuất:** TV1
- **Tiền điều kiện:** Khởi tạo `GameView` ở chế độ `StandardLocalPvP`.
- **Luồng chính:**
  1. Người chơi chọn quân → `RuleEngine.GetValidMovesForColor` sinh nước hợp lệ (kể cả nhập thành, En Passant, phong cấp 4 quân).
  2. `MoveCommand.Execute(board)` cập nhật bàn cờ, lịch sử, `HalfMoveClock`, `TrackedPositionCount`.
  3. `RuleEngine.EvaluateGameStatus` kiểm tra Chiếu, Chiếu hết, Stalemate, hoặc `IsDrawRule` (50 nước, lặp 3 lần, thiếu quân).
  4. Đồng hồ `ChessClock` trừ giờ theo lượt.
- **Luồng ngoại lệ:** Nước làm Vua mình bị chiếu bị `TryAddSafeMove` loại bỏ; hết giờ xét `CanStillCheckmate`.
- **Hậu điều kiện:** Ván đấu kết thúc và ghi kết quả qua `MatchRecordService`.
- **Lớp/Method chính:** `BoardState`, `RuleEngine`, `MoveCommand`, `ChessClock`, `BoardAnalyzer`, `ChessPiece` (6 lớp con).

## UC-05: Đấu luyện với Bot AI (10 cấp)
- **Actor:** Người chơi, Bot AI
- **Phân công đề xuất:** TV1
- **Tiền điều kiện:** Chế độ `PracticeVsBot`.
- **Luồng chính:**
  1. Tạo bản sao bàn cờ bằng `BoardAnalyzer.CloneBoardForSimulation(_board)` (Prototype).
  2. Chạy nền qua `Task.Run` với `CancellationToken` từ `_aiCts`.
  3. `BotMoveSelector.SelectBotMove` chọn nước khai cuộc theo persona hoặc gọi `IAISolver.FindBestMove` / `FindBestMoveTimed` (Minimax + Alpha-Beta + Null-Move Pruning đồng bộ + Check Extension giới hạn 3 + Quiescence Search).
  4. Kiểm tra cảnh báo nước đi ẩu (`BoardAnalyzer.ShouldWarnBlunderMove`) khi người chơi bật tùy chọn.
  5. Kiểm tra `IsDisposed || !IsHandleCreated || token.IsCancellationRequested` trước khi cập nhật UI.
- **Luồng ngoại lệ:** Người chơi đóng `GameView` khi AI đang tính → `_aiCts.Cancel()` dừng tìm kiếm an toàn.
- **Hậu điều kiện:** Bot đi nước hợp lệ trên bàn cờ thật; không treo UI.
- **Lớp/Method chính:** `IAISolver`, `AISolver`, `HeuristicEvaluator`, `BotMoveSelector`, `BoardAnalyzer`, `GameView`.

## UC-06: Đấu giải trí 52 thẻ chiến thuật (Arcade)
- **Actor:** Người chơi, Bot AI (tùy chế độ)
- **Phân công đề xuất:** TV2 (hệ thống thẻ & 10 lớp `CardEffect`) + TV1 (đánh giá trạng thái cờ sau thẻ `EvaluateAfterCard`)
- **Tiền điều kiện:** Chế độ `ArcadeLocalRoom` hoặc `ArcadeQuickBot`.
- **Luồng chính:**
  1. `TacticalCardCatalog.Build52CardDeck()` sinh bộ 52 lá từ `cards.json`.
  2. Khi đạt mốc, rút 3 thẻ khác loại cùng cấp (`DrawThreeDistinctCardsForTier`).
  3. Khi kích hoạt thẻ, `ArcadeCardEngine` gọi đa hình `CardEffects.Get(effect).Use(...)` (Strategy).
  4. Mỗi `CardEffect.Use()` tự kiểm tra lại `CanTarget()` trước khi sửa bàn cờ (không phá bất biến Vua/Tốt hàng cuối).
  5. `RuleEngine.EvaluateAfterCard` xét chiếu/chiếu hết/hòa cho cả hai bên.
- **Luồng ngoại lệ:** Mục tiêu không hợp lệ → trả `CardExecutionResult { Success = false }`, giữ nguyên bàn cờ.
- **Hậu điều kiện:** Hiệu ứng thẻ thực thi an toàn, ghi nhận sự kiện `card:`/`turn:` cho Save/Load.
- **Lớp/Method chính:** `ArcadeCardEngine`, `TacticalCardCatalog`, `CardEffects`, `CardEffect` + 10 lớp con, `RuleEngine.EvaluateAfterCard`.

## UC-07: Lưu tự động & Khôi phục ván đấu dở
- **Actor:** Người chơi
- **Phân công đề xuất:** TV2
- **Tiền điều kiện:** Đang trong ván đấu chưa kết thúc và có ít nhất 1 nước đi.
- **Luồng chính:**
  1. Khi đóng ứng dụng hoặc thoát trận, `GameView.SaveMatch()` xuất `GameSaveDto` (gồm `ArcadeSaveDto` nếu là Arcade) và lưu nguyên tử qua `ISaveStorage.SaveGame`.
  2. Khi mở lại, `LobbyView.ResumeMatch()` đọc file qua `_saves.LoadGame` và gọi `GameSaveValidator.Validate(save)` **trước** khi khởi tạo `GameView`.
  3. Nếu hợp lệ, `GameView` phát lại nước đi/sự kiện và khôi phục đồng hồ, thẻ bài, quân đã ăn.
- **Luồng ngoại lệ:** File hỏng cú pháp JSON hoặc sai nội dung (`e2e5`, thiếu `Arcade`, `card:` thiếu `|`, `turn:` sai màu) → ném `SaveCorruptedException`, bắt tại `LobbyView`, thông báo rõ ràng, không crash và giữ nguyên file gốc.
- **Hậu điều kiện:** Ván đấu khôi phục đúng 100% hoặc báo lỗi an toàn.
- **Lớp/Method chính:** `ISaveStorage`, `JsonSaveStorage`, `GameSaveValidator`, `AtomicFileWriter`, `LobbyView`, `GameView.SaveLoad.cs`.

## UC-08: Xem lại biên bản & Phân tích sau trận
- **Actor:** Người chơi
- **Phân công đề xuất:** TV1 (gợi ý nước tối ưu & đánh giá thế cờ) + TV2 (lịch sử trận & UI phân tích)
- **Tiền điều kiện:** Ván đấu kết thúc hoặc mở lại từ chế độ phân tích.
- **Luồng chính:** Người chơi duyệt từng nước đi bằng nút `< >` hoặc chọn dòng biên bản, xem biểu đồ/đánh giá thế cờ và nhấn phân tích nước tốt nhất tại thế cờ hiện tại qua `IAISolver.FindBestMoveTimed`.
- **Luồng ngoại lệ:** Rời màn hình khi đang phân tích → hủy `_aiCts`, không cập nhật control đã Dispose.
- **Hậu điều kiện:** Người chơi nắm được nước tối ưu và sai lầm trong ván.
- **Lớp/Method chính:** `GameView.Analysis.cs`, `MatchRecordService`, `BoardAnalyzer`, `IAISolver`.

## UC-09: Xem gợi ý nước đi
- **Actor:** Người chơi
- **Phân công đề xuất:** TV1
- **Tiền điều kiện:** Đang trong ván đấu (`GameView`), đến lượt người chơi.
- **Luồng chính:**
  1. Người chơi nhấn nút **"Gợi ý nước đi AI"** (`BtnHint_Click`).
  2. Hệ thống tạo bản sao bàn cờ (Prototype) và chạy `IAISolver.FindBestMoveTimed` ở luồng nền với `CancellationToken` từ `_aiCts`.
  3. Tô sáng ô đi và ô đến của nước đi tốt nhất trên bàn cờ.
- **Luồng ngoại lệ:** Người chơi rời màn hình khi AI đang tính → hủy `_aiCts`, kiểm tra `IsDisposed` trước khi cập nhật giao diện.
- **Hậu điều kiện:** Người chơi nhìn thấy nước đi gợi ý mà không ảnh hưởng trạng thái bàn cờ thật.
- **Lớp/Method chính:** `GameView.BtnHint_Click`, `IAISolver`, `AISolver`, `BoardAnalyzer`.

## UC-10: Đi lại nước trước
- **Actor:** Người chơi
- **Phân công đề xuất:** TV1
- **Tiền điều kiện:** Đang ở chế độ `PracticeVsBot` và đã có ít nhất một nước đi.
- **Luồng chính:**
  1. Người chơi nhấn nút **"Đi lại nước trước"** (`btnUndoMove`).
  2. Hệ thống bỏ nước đi cuối và dựng lại bàn cờ từ đầu theo danh sách nước còn lại.
  3. Tăng biến đếm số lần đi lại (`UndoUsedCount`) để dùng khi chấm 1–3 sao cuối ván.
- **Luồng ngoại lệ:** Chưa có nước đi nào → không thực hiện thao tác.
- **Hậu điều kiện:** Bàn cờ trở về thế cờ trước đó và bộ đếm đi lại được cập nhật.
- **Lớp/Method chính:** `GameView`, `BoardState`, `MoveCommand`.

## UC-11: Tạm dừng ván đấu
- **Actor:** Người chơi
- **Phân công đề xuất:** TV2
- **Tiền điều kiện:** Đang trong ván đấu chưa kết thúc (`GameView`).
- **Luồng chính:**
  1. Người chơi nhấn nút **"Tạm dừng"** (`btnPause`).
  2. Đồng hồ `ChessClock` dừng đếm và bàn cờ tạm bị che để tránh xem trước thế cờ.
  3. Người chơi nhấn **"Chơi tiếp"** để mở lại bàn cờ và tiếp tục đếm giờ.
- **Luồng ngoại lệ:** Đang ở trạng thái kết thúc ván hoặc phân tích → không cho tạm dừng.
- **Hậu điều kiện:** Trạng thái bàn cờ và thời gian còn lại được giữ nguyên.
- **Lớp/Method chính:** `GameView`, `ChessClock`.

## UC-12: Xem kết quả & Tái đấu
- **Actor:** Người chơi
- **Phân công đề xuất:** TV2
- **Tiền điều kiện:** Ván đấu kết thúc (chiếu hết, hết nước đi, hòa theo luật, đầu hàng hoặc hết giờ).
- **Luồng chính:**
  1. `GameView.ConcludeMatch` gọi `MatchRecordService.BuildAndRecordMatch` để tính toán thống kê, ước lượng độ chính xác và lưu lịch sử, tiến độ sao (`practice_progress.json`), hồ sơ tài khoản (`accounts.json`).
  2. Xóa tệp ván dở (nếu có) và hiển thị bảng kết quả `GameResultForm`.
  3. Người chơi chọn: **Tái đấu** (`PostMatchAction.Rematch`), **Phân tích sau trận** (`UC-08`), hoặc quay về màn chọn chế độ.
- **Luồng ngoại lệ:** Nhấn `Esc` trên bảng kết quả để đóng nhanh hộp thoại.
- **Hậu điều kiện:** Kết quả ván đấu được lưu trữ bền vững và người chơi chuyển sang hành động tiếp theo.
- **Lớp/Method chính:** `GameView.ConcludeMatch`, `GameResultForm`, `MatchRecordService`, `MatchResultSummary`.

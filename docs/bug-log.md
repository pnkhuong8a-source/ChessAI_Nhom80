# Bug Log

Mỗi lỗi có ít nhất một test khóa lại (regression test), để sửa code sau này không làm lỗi quay lại.

| ID | Bước tái hiện | Root Cause | Commit | Test | Kết quả |
|---|---|---|---|---|---|
| BUG-01 | Dùng thẻ cho Tốt tiến 2 ô khi Tốt Trắng ở a6. Tốt tới a8, đứng kẹt ở đó và không được phong cấp. | Thẻ không kiểm tra ô đến có phải hàng cuối hay không. | `a570460` | `CardBugTests.PawnSprint_CannotJumpToLastRow` | PASS |
| BUG-02 | Đen đi d7-d5, Trắng dùng thẻ xóa Tốt d5, rồi vẫn bắt được Tốt qua đường bằng Tốt e5. | `RuleEngine` chỉ xem nước đi cuối, không kiểm tra Tốt đó còn trên bàn hay không. | `a570460` | `CardBugTests.EnPassant_NotAllowed_WhenPawnWasRemovedByCard` | PASS |
| BUG-03 | Dùng thẻ đổi chỗ, chọn Tốt a2 rồi Xe a8. Tốt đứng ở hàng cuối và không được phong cấp. | Thẻ cho đổi với mọi quân cùng màu, không loại trường hợp đưa Tốt tới hàng cuối. | `a570460` | `CardBugTests.AllySwap_CannotPutPawnOnLastRow` | PASS |
| BUG-04 | Làm hỏng `practice_progress.json` rồi chơi xong một ván luyện. Tiến độ của mọi người chơi bị mất. | Đọc file lỗi thì coi như file trống, sau đó ghi đè lên mà không sao lưu. | `a570460` | `SaveFileBugTests.PracticeProgress_CorruptedFile_IsBackedUp` | PASS |
| BUG-05 | Tạo bàn cờ từ chuỗi FEN có hàng chỉ 7 ô hoặc tới 9 ô. Chuỗi sai vẫn được chấp nhận. | `PieceFactory` chỉ đếm số hàng, không đếm số ô trong từng hàng. | `a570460` | `SaveFileBugTests.Fen_WrongRowLength_Throws` | PASS |
| BUG-06 | Đăng nhập có chọn "Ghi nhớ" rồi mở `remember_login.json`. Mật khẩu hiện nguyên văn. | Lưu cả mật khẩu vào file thay vì chỉ lưu tên đăng nhập. | `a570460` | `SaveFileBugTests.RememberLogin_DoesNotSavePassword` | PASS |

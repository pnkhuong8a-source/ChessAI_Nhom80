# CHESS GO

Game cờ vua trên Windows, viết bằng C# và WinForms. Bài tập lớn môn Lập trình hướng đối tượng (MI4090), Nhóm 80.

## Có gì trong game

- **Đấu luyện:** đấu với bot 10 cấp độ, có gợi ý nước đi, cảnh báo nước đi ẩu và đi lại.
- **Đấu thường:** 2 người chơi trên cùng một máy.
- **Đấu giải trí:** cờ vua kết hợp bộ 52 thẻ (16 loại thẻ), đấu với bot hoặc 2 người cùng máy.
- Đồng hồ thi đấu, tạm dừng, lưu ván dở và chơi tiếp, phân tích sau trận, hồ sơ và lịch sử đấu.

## Cách chạy

Cần Windows và [.NET 10 SDK](https://dotnet.microsoft.com/download).

- **Visual Studio:** mở `ChessAI.slnx`, chọn `ChessGame.App` làm Startup Project, bấm F5.
- **Dòng lệnh:** `dotnet run --project ChessGame.App`

Chạy test: `dotnet test ChessGame.Tests` (hiện đạt **223/223 PASS**, không cần mở giao diện).

Đóng gói để chạy trên máy không cài .NET:

```
dotnet publish ChessGame.App -c Release -r win-x64 --self-contained true -o publish
```

Gửi **cả thư mục** `publish`, vì `ChessGame.App.exe` cần các file nằm cạnh nó.

## Cấu trúc

| Project | Nhiệm vụ |
|---|---|
| `ChessGame.Core` | Luật cờ, AI, thẻ bài, ghi kết quả ván đấu. Không dùng WinForms. |
| `ChessGame.Data` | Đọc và ghi file JSON an toàn (ghi nguyên tử qua `AtomicFileWriter`) |
| `ChessGame.App` | Giao diện WinForms |
| `ChessGame.Tests` | Unit test (xUnit), chạy không cần mở giao diện |

`App` dùng `Data` và `Core`, `Data` dùng `Core`, `Core` không phụ thuộc project nào.

`AppServices` là nơi duy nhất tạo các lớp lưu dữ liệu. `Form1` đưa chúng cho từng màn hình qua constructor, nên muốn đổi cách lưu chỉ cần sửa `AppServices`.

## Design Pattern

| Mẫu | Ở đâu | Để làm gì |
|---|---|---|
| Strategy | `Arcade/Cards` | Mỗi kiểu hiệu ứng thẻ là một lớp con của `CardEffect` |
| Command | `IBoardCommand`, `MoveCommand` | Đóng gói nước đi với `Execute()` và `Undo()` trên `BoardState` |
| Prototype | `ChessPiece.Clone()` | Sao chép bàn cờ để AI tính thử mà không đụng bàn cờ thật |
| Mediator | `INavigator`, `Form1` | Các màn hình chuyển qua lại mà không cần biết nhau |
| Simple Factory | `PieceFactory` | Tạo đối tượng quân cờ và dựng bàn cờ từ chuỗi FEN (không phải GoF Factory Method) |

## Thuật toán

- Minimax kết hợp cắt tỉa Alpha-Beta, chọn nước đi cho bot.
- Sắp xếp nước đi MVV-LVA để cắt tỉa được nhiều hơn.
- Quiescence search: tính tiếp các nước ăn quân để không dừng giữa chừng.
- Đánh giá thế cờ theo giá trị quân và vị trí đứng.
- Kiểm tra chiếu, chiếu hết, hết nước đi, lặp 3 lần và luật 50 nước.

## Chỉnh game không cần sửa code

Các file nằm trong `ChessGame.App/Levels` (bản đã đóng gói: thư mục `Levels`):

- `cards.json`: tên, mô tả, cấp và hiệu ứng của 16 loại thẻ.
- `bot_levels.json`: độ sâu, tỉ lệ đi kém và thời gian nghĩ của 10 cấp bot.

File bị thiếu hoặc sai thì game báo và dùng dữ liệu mặc định.

## Tài liệu

- [Bug Log (BUG-01 → BUG-25)](docs/bug-log.md)
- [Đặc tả 12 Use Case](docs/use-cases.md)
- [UML & Sơ đồ thiết kế](docs/uml-and-diagrams.md)
- [Ma trận truy vết & Playtest](docs/traceability-and-testing.md)
- [Phân công nhóm & Kiểm toán Git](docs/team-and-git-audit.md)

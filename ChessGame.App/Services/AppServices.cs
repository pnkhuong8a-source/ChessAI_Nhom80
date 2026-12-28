using ChessGame.Core.AI;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Models;
using ChessGame.Core.Services;
using ChessGame.Data;
using ChessGame.Data.Repositories;

namespace ChessGame.App.Services
{
    // Nơi DUY NHẤT tạo ra các lớp lưu dữ liệu thật (Composition Root).
    // Muốn đổi cách lưu (ví dụ JSON sang SQLite) thì chỉ sửa ở đây.
    // Program tạo 1 lần, Form1 lấy ra đưa cho từng màn hình qua constructor.
    public class AppServices
    {
        private readonly JsonSaveStorage _saveStorage = new();

        public IAccountRepository Accounts { get; } = new JsonAccountRepository();
        public IPracticeProgressRepository PracticeProgress { get; } = new JsonPracticeProgressRepository();
        public IMatchHistoryRepository MatchHistory { get; } = new JsonMatchHistoryRepository();
        public ISaveStorage Saves => _saveStorage;
        public ISaveLibrary SaveLibrary => _saveStorage;
        public IAISolver AiSolver { get; } = new AISolver();
        public MatchRecordService MatchRecords { get; }

        public AppServices()
        {
            MatchRecords = new MatchRecordService(Accounts, PracticeProgress, MatchHistory);
        }

        // Giữ tương thích ngược cho đường dẫn file lưu đơn cũ nếu cần
        public string GetSavePath(UserAccountRecord? account) => AppDataPaths.GetSaveFilePath(account?.Username);

        // Thư mục chứa toàn bộ slot ván dở của tài khoản dưới %LocalAppData%\ChessGameApp\saves\<user>\
        public string GetUserSavesDirectory(UserAccountRecord? account) => AppDataPaths.GetUserSavesDirectory(account?.Username);

        // Tạo đường dẫn slot mới cho mỗi ván đấu mới
        public string CreateNewSavePath(UserAccountRecord? account) => AppDataPaths.CreateNewSaveFilePath(account?.Username);
    }
}

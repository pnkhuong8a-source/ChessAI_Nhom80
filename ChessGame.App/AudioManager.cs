using System.Media;

namespace ChessGame.App
{
    public static class AudioManager
    {
        private static readonly string SoundsFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Sounds");

        private static readonly SoundPlayer _movePlayer = new SoundPlayer(Path.Combine(SoundsFolder, "move.wav"));
        private static readonly SoundPlayer _capturePlayer = new SoundPlayer(Path.Combine(SoundsFolder, "capture.wav"));
        private static readonly SoundPlayer _checkPlayer = new SoundPlayer(Path.Combine(SoundsFolder, "check.wav"));
        private static readonly SoundPlayer _gameOverPlayer = new SoundPlayer(Path.Combine(SoundsFolder, "gameover.wav"));

        /// <summary>
        /// Trạng thái bật/tắt âm thanh (gắn với nút Loa trên giao diện Cài đặt)
        /// </summary>
        public static bool IsMuted { get; set; } = false;

        /// <summary>
        /// Nạp trước âm thanh vào RAM để khi đi quân không bị trễ tiếng
        /// </summary>
        public static void PreloadAll()
        {
            TryLoad(_movePlayer);
            TryLoad(_capturePlayer);
            TryLoad(_checkPlayer);
            TryLoad(_gameOverPlayer);
        }

        private static void TryLoad(SoundPlayer player)
        {
            try
            {
                if (File.Exists(player.SoundLocation))
                    player.LoadAsync();
            }
            catch
            {
                // Bỏ qua nếu file đang bận hoặc chưa tồn tại
            }
        }

        private static void PlaySound(SoundPlayer player)
        {
            if (IsMuted) return;

            try
            {
                if (File.Exists(player.SoundLocation))
                {
                    player.Stop();
                    player.Play(); // Phát bất đồng bộ, không làm khựng giao diện bàn cờ
                }
            }
            catch
            {
                // Tránh crash ứng dụng nếu máy tính không có thiết bị phát âm thanh
            }
        }

        public static void PlayMove() => PlaySound(_movePlayer);
        public static void PlayCapture() => PlaySound(_capturePlayer);
        public static void PlayCheck() => PlaySound(_checkPlayer);
        public static void PlayGameOver() => PlaySound(_gameOverPlayer);
    }
}
using ChessGame.App.Services;
using ChessGame.Core.Exceptions;
using ChessGame.Data;

namespace ChessGame.App
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            AudioManager.LoadSettings();
            LoadGameData();
            Application.Run(new Form1(new AppServices()));
        }

        // Đọc thẻ bài và cấp độ bot từ thư mục Levels. File hỏng thì báo và dùng bộ mặc định trong code.
        private static void LoadGameData()
        {
            try
            {
                JsonGameData.LoadAll(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Levels"));
            }
            catch (GameDataException ex)
            {
                MessageBox.Show(ex.Message + "\nGame sẽ dùng dữ liệu mặc định.", "Dữ liệu game bị lỗi");
            }
        }
    }
}

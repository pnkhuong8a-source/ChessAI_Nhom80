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
            // Nạp sẵn 4 file .wav vào bộ nhớ
            AudioManager.PreloadAll();
            Application.Run(new Form1());
        }
    }
}
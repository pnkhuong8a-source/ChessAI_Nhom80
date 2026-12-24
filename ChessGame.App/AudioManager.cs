using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using ChessGame.Data;

namespace ChessGame.App
{
    public static class AudioManager
    {
        private static readonly string SoundsFolder =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Sounds");

        private static readonly List<GCHandle> _pinnedHandles = new();

        private static readonly IntPtr _movePtr;
        private static readonly IntPtr _capturePtr;
        private static readonly IntPtr _checkPtr;
        private static readonly IntPtr _gameOverPtr;

        private const uint SND_ASYNC = 0x0001;
        private const uint SND_NODEFAULT = 0x0002;
        private const uint SND_MEMORY = 0x0004;

        [DllImport("winmm.dll", SetLastError = true)]
        private static extern bool PlaySound(IntPtr pszSound, IntPtr hmod, uint fdwSound);

        // Dùng riêng cho nhạc nền: PlaySound chỉ phát được 1 tiếng một lúc, nên nhạc phải đi đường khác
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern int mciSendString(string command, StringBuilder? result, int resultLength, IntPtr callback);

        private static readonly string SettingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");

        public static bool IsMuted { get; set; } = false;
        public static int MusicVolume { get; private set; }   // 0 (tắt) đến 100

        static AudioManager()
        {
            _movePtr = LoadWavToPinnedMemory("move.wav");
            _capturePtr = LoadWavToPinnedMemory("capture.wav");
            _checkPtr = LoadWavToPinnedMemory("check.wav");
            _gameOverPtr = LoadWavToPinnedMemory("gameover.wav");

            AppDomain.CurrentDomain.ProcessExit += (_, _) => ReleasePinnedBuffers();
        }

        private static void ReleasePinnedBuffers()
        {
            try
            {
                PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AudioManager] Lỗi dừng âm thanh khi thoát: {ex.Message}");
            }

            foreach (var handle in _pinnedHandles)
            {
                if (handle.IsAllocated)
                    handle.Free();
            }
            _pinnedHandles.Clear();
        }

        private static IntPtr LoadWavToPinnedMemory(string fileName)
        {
            try
            {
                string path = Path.Combine(SoundsFolder, fileName);
                if (!File.Exists(path)) return IntPtr.Zero;

                byte[] rawBytes = File.ReadAllBytes(path);
                byte[] trimmedBytes = TrimLeadingSilence(rawBytes);

                // Ghim vùng nhớ cố định trong RAM để phát tức thì không qua ổ cứng
                GCHandle handle = GCHandle.Alloc(trimmedBytes, GCHandleType.Pinned);
                _pinnedHandles.Add(handle);
                return handle.AddrOfPinnedObject();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AudioManager] Lỗi nạp file âm thanh '{fileName}': {ex.Message}");
                return IntPtr.Zero;
            }
        }

        /// <summary>
        /// Tự động cắt bỏ đoạn im lặng ở đầu file WAV 16-bit PCM để tiếng vang lên ngay lập tức
        /// </summary>
        private static byte[] TrimLeadingSilence(byte[] wav)
        {
            if (wav.Length < 44) return wav;
            if (Encoding.ASCII.GetString(wav, 0, 4) != "RIFF" ||
                Encoding.ASCII.GetString(wav, 8, 4) != "WAVE")
                return wav;

            short audioFormat = 0;
            short blockAlign = 0;
            short bitsPerSample = 0;
            int dataHeaderPos = -1;
            int dataStart = -1;
            int dataSize = 0;

            int pos = 12;
            while (pos + 8 <= wav.Length)
            {
                string chunkId = Encoding.ASCII.GetString(wav, pos, 4);
                int chunkSize = BitConverter.ToInt32(wav, pos + 4);
                if (chunkSize < 0 || pos + 8 + chunkSize > wav.Length) break;

                if (chunkId == "fmt " && chunkSize >= 16)
                {
                    audioFormat = BitConverter.ToInt16(wav, pos + 8);
                    blockAlign = BitConverter.ToInt16(wav, pos + 20);
                    bitsPerSample = BitConverter.ToInt16(wav, pos + 22);
                }
                else if (chunkId == "data")
                {
                    dataHeaderPos = pos;
                    dataStart = pos + 8;
                    dataSize = chunkSize;
                    break;
                }

                pos += 8 + chunkSize + (chunkSize % 2);
            }

            if (audioFormat != 1 || bitsPerSample != 16 || dataStart < 0 || blockAlign <= 0)
                return wav;

            int firstAudibleByte = dataStart + dataSize;
            for (int i = dataStart; i + 1 < dataStart + dataSize; i += 2)
            {
                short sample = BitConverter.ToInt16(wav, i);
                if (Math.Abs((int)sample) > 350)
                {
                    firstAudibleByte = i;
                    break;
                }
            }

            int trimBytes = ((firstAudibleByte - dataStart) / blockAlign) * blockAlign;
            if (trimBytes <= 0) return wav;

            byte[] result = new byte[wav.Length - trimBytes];
            Buffer.BlockCopy(wav, 0, result, 0, dataStart);
            Buffer.BlockCopy(wav, dataStart + trimBytes, result, dataStart, wav.Length - (dataStart + trimBytes));

            BitConverter.GetBytes(result.Length - 8).CopyTo(result, 4);
            BitConverter.GetBytes(dataSize - trimBytes).CopyTo(result, dataHeaderPos + 4);
            return result;
        }

        private static void PlayPtr(IntPtr soundPtr)
        {
            if (IsMuted || soundPtr == IntPtr.Zero) return;
            try
            {
                PlaySound(soundPtr, IntPtr.Zero, SND_MEMORY | SND_ASYNC | SND_NODEFAULT);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AudioManager] Lỗi phát âm thanh: {ex.Message}");
            }
        }

        // Gọi 1 lần khi mở game: đọc cài đặt cũ rồi bật nhạc
        public static void LoadSettings()
        {
            var settings = JsonSettings.Load(SettingsPath);
            IsMuted = !settings.SoundOn;
            MusicVolume = Math.Clamp(settings.MusicVolume, 0, 100);

            string path = Path.Combine(SoundsFolder, "music.mp3");
            mciSendString($"open \"{path}\" type mpegvideo alias music", null, 0, IntPtr.Zero);
            UpdateMusic();
        }

        public static void ToggleSound()
        {
            IsMuted = !IsMuted;
            SaveSettings();
        }

        // Mỗi lần bấm tăng 25%, đang 100% thì quay về tắt
        public static void ChangeMusicVolume()
        {
            MusicVolume = MusicVolume >= 100 ? 0 : MusicVolume + 25;
            UpdateMusic();
            SaveSettings();
        }

        private static void UpdateMusic()
        {
            mciSendString($"setaudio music volume to {MusicVolume * 10}", null, 0, IntPtr.Zero);   // Windows tính từ 0 đến 1000
            mciSendString(MusicVolume > 0 ? "play music repeat" : "pause music", null, 0, IntPtr.Zero);
        }

        private static void SaveSettings() =>
            JsonSettings.Save(SettingsPath, new GameSettings(SoundOn: !IsMuted, MusicVolume: MusicVolume));

        public static void PlayMove() => PlayPtr(_movePtr);
        public static void PlayCapture() => PlayPtr(_capturePtr != IntPtr.Zero ? _capturePtr : _movePtr);
        public static void PlayCheck() => PlayPtr(_checkPtr != IntPtr.Zero ? _checkPtr : _movePtr);
        public static void PlayGameOver() => PlayPtr(_gameOverPtr != IntPtr.Zero ? _gameOverPtr : _movePtr);
    }
}
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using ChessGame.Core.Models;

namespace ChessGame.Data.Repositories
{
    public class JsonAccountRepository : IAccountRepository
    {
        private const string HashPrefix = "pbkdf2$";
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 100_000;

        private readonly string _accountsFile;
        private readonly string _rememberFile;

        public JsonAccountRepository(string? baseDirectory = null)
        {
            string root = baseDirectory ?? AppDomain.CurrentDomain.BaseDirectory;
            _accountsFile = Path.Combine(root, "accounts.json");
            _rememberFile = Path.Combine(root, "remember_login.json");
        }

        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                KeySize);

            return $"{HashPrefix}{Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        private static bool VerifyPassword(string inputPassword, string storedValue, out bool needsUpgrade)
        {
            needsUpgrade = false;

            if (string.IsNullOrEmpty(storedValue))
                return false;

            if (!storedValue.StartsWith(HashPrefix, StringComparison.Ordinal))
            {
                bool legacyMatch = string.Equals(storedValue, inputPassword, StringComparison.Ordinal);
                needsUpgrade = legacyMatch;
                return legacyMatch;
            }

            string[] parts = storedValue.Split('$');
            if (parts.Length != 3)
                return false;

            try
            {
                byte[] salt = Convert.FromBase64String(parts[1]);
                byte[] expectedHash = Convert.FromBase64String(parts[2]);
                byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                    inputPassword,
                    salt,
                    Iterations,
                    HashAlgorithmName.SHA256,
                    expectedHash.Length);

                return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
            }

            catch (Exception ex) when (ex is FormatException or ArgumentException)
            {
                // Chuỗi mật khẩu đã lưu bị sai định dạng -> coi như sai mật khẩu
                Debug.WriteLine($"[Accounts] Mật khẩu đã lưu sai định dạng: {ex.Message}");
                return false;
            }

            {
                return false;
            }
        }

        private List<UserAccountRecord> LoadAll()
        {
            if (!File.Exists(_accountsFile))
                return new List<UserAccountRecord>();

            try
            {
                string json = File.ReadAllText(_accountsFile);
                var list = JsonSerializer.Deserialize<List<UserAccountRecord>>(json) ?? new List<UserAccountRecord>();
                foreach (var acc in list)
                {
                    acc.MatchHistory ??= new List<MatchHistoryRecord>();
                    if (string.IsNullOrWhiteSpace(acc.AvatarId))
                        acc.AvatarId = "knight";
                }
                return list;
            }
                        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[Accounts] Không đọc được accounts.json: {ex.Message}");
                BackupBrokenFile(_accountsFile);   // giữ lại dữ liệu cũ trước khi bị ghi đè
                return new List<UserAccountRecord>();
            }
        }

        private bool SaveAll(List<UserAccountRecord> accounts)
        {
            try
            {
                string json = JsonSerializer.Serialize(accounts, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_accountsFile + ".tmp", json);                   // ghi ra file tạm trước
                File.Move(_accountsFile + ".tmp", _accountsFile, overwrite: true); // xong mới thay file thật
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[Accounts] Không ghi được accounts.json: {ex.Message}");
                return false;
            }
        }

        // File đọc bị lỗi -> chép sang file .bak để không mất dữ liệu cũ
        private static void BackupBrokenFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Copy(path, $"{path}.loi_{DateTime.Now:yyyyMMdd_HHmmss}.bak", overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[Accounts] Không sao lưu được file lỗi: {ex.Message}");
            }
        }

        public void UpdateAccount(UserAccountRecord updated)
        {
            var accounts = LoadAll();
            var match = accounts.FirstOrDefault(a =>
                a.Username.Equals(updated.Username, StringComparison.OrdinalIgnoreCase));
            if (match != null)
            {
                match.FullName = updated.FullName;
                match.Nationality = updated.Nationality;
                match.AvatarId = string.IsNullOrWhiteSpace(updated.AvatarId) ? "knight" : updated.AvatarId;
                match.Wins = updated.Wins;
                match.Losses = updated.Losses;
                match.Draws = updated.Draws;
                match.MatchHistory = updated.MatchHistory ?? new List<MatchHistoryRecord>();
                SaveAll(accounts);
            }
        }

        public (bool Success, string Message) Register(string fullName, string username, string password, string nationality)
        {
            var accounts = LoadAll();
            if (accounts.Any(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
            {
                return (false, "Tên tài khoản này đã tồn tại! Vui lòng chọn tên tài khoản khác.");
            }

            accounts.Add(new UserAccountRecord
            {
                FullName = fullName,
                Username = username,
                Password = HashPassword(password),
                Nationality = nationality,
                AvatarId = "knight",
                MatchHistory = new List<MatchHistoryRecord>()
            });
            if (!SaveAll(accounts))
                return (false, "Không lưu được tài khoản (lỗi ghi file). Vui lòng thử lại.");
            return (true, $"Chào mừng {fullName} ({nationality})!\nĐăng ký thành công, bạn có thể đăng nhập ngay bây giờ.");
        }

        public (AuthStatus Status, string Message, UserAccountRecord? Account) Authenticate(string username, string password)
        {
            var accounts = LoadAll();
            var user = accounts.FirstOrDefault(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase));

            if (user == null)
            {
                return (AuthStatus.AccountNotFound,
                    "Tài khoản chưa tồn tại! Bạn chưa đăng ký, vui lòng bấm ĐĂNG KÝ TÀI KHOẢN trước.", null);
            }

            if (!VerifyPassword(password, user.Password, out bool needsUpgrade))
            {
                return (AuthStatus.WrongPassword,
                    "Nhập sai mật khẩu! Vui lòng kiểm tra lại.", null);
            }

            if (needsUpgrade)
            {
                user.Password = HashPassword(password);
                SaveAll(accounts);
            }

            user.MatchHistory ??= new List<MatchHistoryRecord>();
            if (string.IsNullOrWhiteSpace(user.AvatarId))
                user.AvatarId = "knight";
            return (AuthStatus.Success, "Đăng nhập thành công!", user);
        }

        public void SaveRemembered(string? username, string? password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                if (File.Exists(_rememberFile)) File.Delete(_rememberFile);
                return;
            }

            var data = new UserAccountRecord { Username = username, Password = password };
            File.WriteAllText(_rememberFile, JsonSerializer.Serialize(data));
        }

        public UserAccountRecord? LoadRemembered()
        {
            if (!File.Exists(_rememberFile)) return null;
            try
            {
                return JsonSerializer.Deserialize<UserAccountRecord>(File.ReadAllText(_rememberFile));
            }

            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[Accounts] Không đọc được file nhớ đăng nhập: {ex.Message}");
                return null;
            }

            {
                return null;
            }
        }
    }
}
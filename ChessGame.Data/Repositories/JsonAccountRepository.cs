using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ChessGame.Core.Models;

namespace ChessGame.Data.Repositories
{
    public class JsonAccountRepository : IAccountRepository
    {
        private readonly string _accountsFile;
        private readonly string _rememberFile;

        public JsonAccountRepository(string? baseDirectory = null)
        {
            string root = baseDirectory ?? AppDomain.CurrentDomain.BaseDirectory;
            _accountsFile = Path.Combine(root, "accounts.json");
            _rememberFile = Path.Combine(root, "remember_login.json");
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
            catch
            {
                return new List<UserAccountRecord>();
            }
        }

        private void SaveAll(List<UserAccountRecord> accounts)
        {
            string json = JsonSerializer.Serialize(accounts, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_accountsFile, json);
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
                Password = password,
                Nationality = nationality,
                AvatarId = "knight",
                MatchHistory = new List<MatchHistoryRecord>()
            });
            SaveAll(accounts);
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

            if (user.Password != password)
            {
                return (AuthStatus.WrongPassword,
                    "Nhập sai mật khẩu! Vui lòng kiểm tra lại.", null);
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
            catch
            {
                return null;
            }
        }
    }
}
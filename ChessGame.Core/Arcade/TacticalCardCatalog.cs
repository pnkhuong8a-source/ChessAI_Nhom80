using System;
using System.Collections.Generic;
using System.Linq;
using ChessGame.Core.Entities;
using ChessGame.Core.Entities.Pieces;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Arcade
{
    public static class TacticalCardCatalog
    {
        public static readonly TacticalCard[] CardTemplates =
        {
            // ==================== CẤP 1 • SƠ CẤP ====================
            new()
            {
                Tier = 1, TierName = "CẤP 1 • SƠ CẤP", Name = "Khiên Bảo Hộ", Symbol = "🛡",
                Description = "Dùng ngay: Triệu hồi lại 1 quân Tốt đồng minh vào ô trống trên hàng xuất phát.",
                AccentHex = "#3A8456", Effect = TacticalCardEffect.RevivePawn
            },
            new()
            {
                Tier = 1, TierName = "CẤP 1 • SƠ CẤP", Name = "Bước Nhảy Linh Hoạt", Symbol = "⏫",
                Description = "Chọn 1 quân Tốt của bạn có 2 ô trống phía trước để tiến thẳng 2 ô ngay lập tức.",
                AccentHex = "#3A8456", Effect = TacticalCardEffect.PawnSprint
            },
            new()
            {
                Tier = 1, TierName = "CẤP 1 • SƠ CẤP", Name = "Hoán Đổi Vị Trí", Symbol = "⇄",
                Description = "Chọn lần lượt 2 quân cờ đồng minh (trừ Vua) để hoán đổi vị trí cho nhau.",
                AccentHex = "#3A8456", Effect = TacticalCardEffect.AllySwap
            },
            new()
            {
                Tier = 1, TierName = "CẤP 1 • SƠ CẤP", Name = "Tái Triển Khai", Symbol = "↺",
                Description = "Chọn 1 Mã hoặc Tượng của bạn ở nửa sân đối phương để rút về hàng xuất phát.",
                AccentHex = "#3A8456", Effect = TacticalCardEffect.RetreatMinorPiece
            },

            // ==================== CẤP 2 • TRUNG CẤP ====================
            new()
            {
                Tier = 2, TierName = "CẤP 2 • TRUNG CẤP", Name = "Tia Chớp Tiêu Diệt", Symbol = "⚡",
                Description = "Chọn 1 quân Tốt bất kỳ của đối thủ trên bàn cờ để loại bỏ ngay lập tức.",
                AccentHex = "#2C6CAE", Effect = TacticalCardEffect.SmiteEnemyPawn
            },
            new()
            {
                Tier = 2, TierName = "CẤP 2 • TRUNG CẤP", Name = "Chiến Thuật Hồi Sinh", Symbol = "✚",
                Description = "Dùng ngay: Triệu hồi 1 quân Mã hoặc Tượng đồng minh vào ô trống hàng cuối.",
                AccentHex = "#2C6CAE", Effect = TacticalCardEffect.ReviveMinorPiece
            },
            new()
            {
                Tier = 2, TierName = "CẤP 2 • TRUNG CẤP", Name = "Bước Nhảy Kỵ Sĩ", Symbol = "♞",
                Description = "Chọn 1 Xe hoặc Tượng của bạn, sau đó chọn ô nhảy hình chữ L như quân Mã.",
                AccentHex = "#2C6CAE", Effect = TacticalCardEffect.KnightLeap
            },
            new()
            {
                Tier = 2, TierName = "CẤP 2 • TRUNG CẤP", Name = "Dịch Chuyển Hoàng Gia", Symbol = "♔",
                Description = "Chọn 1 quân Xe đồng minh bất kỳ để hoán đổi vị trí trực tiếp với Vua của bạn.",
                AccentHex = "#2C6CAE", Effect = TacticalCardEffect.RoyalSwitch
            },

            // ==================== CẤP 3 • CAO CẤP ====================
            new()
            {
                Tier = 3, TierName = "CẤP 3 • CAO CẤP", Name = "Ám Sát Tầm Xa", Symbol = "🎯",
                Description = "Chọn 1 quân Xe, Mã hoặc Tượng của đối thủ để tiêu diệt ngay lập tức.",
                AccentHex = "#924EB0", Effect = TacticalCardEffect.SnipeMajorMinor
            },
            new()
            {
                Tier = 3, TierName = "CẤP 3 • CAO CẤP", Name = "Thăng Cấp Chiến Xa", Symbol = "♜",
                Description = "Chọn 1 quân Tốt của bạn trên bàn cờ để phong cấp thành quân Xe ngay lập tức.",
                AccentHex = "#924EB0", Effect = TacticalCardEffect.PromoteToRook
            },
            new()
            {
                Tier = 3, TierName = "CẤP 3 • CAO CẤP", Name = "Triệu Hồi Chiến Xa", Symbol = "🏰",
                Description = "Dùng ngay: Triệu hồi 1 quân Xe đồng minh vào ô trống trên hàng xuất phát.",
                AccentHex = "#924EB0", Effect = TacticalCardEffect.SummonRook
            },
            new()
            {
                Tier = 3, TierName = "CẤP 3 • CAO CẤP", Name = "Xung Kích Cận Chiến", Symbol = "⚔",
                Description = "Chọn 1 Tốt đối thủ đang đứng kề cạnh Mã hoặc Tượng của bạn để tiêu diệt.",
                AccentHex = "#924EB0", Effect = TacticalCardEffect.AdjacentStrike
            },

            // ==================== CẤP 4 • TỐI THƯỢNG ====================
            new()
            {
                Tier = 4, TierName = "CẤP 4 • TỐI THƯỢNG", Name = "Phong Hậu Tức Thì", Symbol = "♛",
                Description = "Chọn 1 quân Tốt bất kỳ của bạn trên bàn cờ để phong cấp thành Hậu ngay lập tức!",
                AccentHex = "#B63636", Effect = TacticalCardEffect.InstantQueen
            },
            new()
            {
                Tier = 4, TierName = "CẤP 4 • TỐI THƯỢNG", Name = "Lượt Đi Kép", Symbol = "⏳",
                Description = "Dùng ngay: Sau nước đi tiếp theo của bạn, bạn được đi thêm 1 nước liên tiếp!",
                AccentHex = "#B63636", Effect = TacticalCardEffect.DoubleTurn
            },
            new()
            {
                Tier = 4, TierName = "CẤP 4 • TỐI THƯỢNG", Name = "Thiên Thạch Hủy Diệt", Symbol = "☄",
                Description = "Chọn 1 quân cờ bất kỳ của đối thủ (trừ Vua và Hậu) để tiêu diệt ngay lập tức!",
                AccentHex = "#B63636", Effect = TacticalCardEffect.MeteorStrike
            },
            new()
            {
                Tier = 4, TierName = "CẤP 4 • TỐI THƯỢNG", Name = "Hồi Sinh Nữ Hoàng", Symbol = "👑",
                Description = "Dùng ngay: Triệu hồi 1 quân Hậu đồng minh vào ô trống trên hàng xuất phát!",
                AccentHex = "#B63636", Effect = TacticalCardEffect.SummonQueen
            }
        };

        public static List<TacticalCard> Build52CardDeck()
        {
            var deck = new List<TacticalCard>(52);
            int cardId = 1;
            for (int tier = 1; tier <= 4; tier++)
            {
                var templates = CardTemplates.Where(t => t.Tier == tier).ToArray();
                for (int i = 0; i < templates.Length; i++)
                {
                    int copies = (i == 0) ? 4 : 3;
                    for (int c = 0; c < copies; c++)
                    {
                        var tpl = templates[i];
                        deck.Add(new TacticalCard
                        {
                            CardId = cardId++,
                            Tier = tpl.Tier,
                            TierName = tpl.TierName,
                            Name = tpl.Name,
                            Symbol = tpl.Symbol,
                            Description = tpl.Description,
                            AccentHex = tpl.AccentHex,
                            Effect = tpl.Effect
                        });
                    }
                }
            }
            return deck;
        }

        public static TacticalCard[] DrawThreeDistinctCardsForTier(List<TacticalCard> deck, int tier)
        {
            var availableInTier = deck.Where(c => c.Tier == tier).ToList();
            if (availableInTier.Select(c => c.Effect).Distinct().Count() < 3)
            {
                int nextId = deck.Count + 1;
                foreach (var tpl in CardTemplates.Where(t => t.Tier == tier))
                {
                    for (int c = 0; c < 3; c++)
                    {
                        deck.Add(new TacticalCard
                        {
                            CardId = nextId++,
                            Tier = tpl.Tier,
                            TierName = tpl.TierName,
                            Name = tpl.Name,
                            Symbol = tpl.Symbol,
                            Description = tpl.Description,
                            AccentHex = tpl.AccentHex,
                            Effect = tpl.Effect
                        });
                    }
                }
                availableInTier = deck.Where(c => c.Tier == tier).ToList();
            }

            var picked = availableInTier
                .OrderBy(_ => Random.Shared.Next())
                .GroupBy(c => c.Effect)
                .Select(g => g.First())
                .Take(3)
                .ToArray();

            foreach (var card in picked)
            {
                deck.Remove(card);
            }

            return picked;
        }
    }
}

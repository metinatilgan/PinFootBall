using System;
using UnityEngine;

namespace PinFootball.Runtime.Systems
{
    public enum CosmeticKind
    {
        CoinSkin,
        NailSkin,
        BoardTheme
    }

    public enum CoinSizePreset
    {
        Small,
        Medium,
        Large,
        Custom
    }

    [Serializable]
    public struct CosmeticDefinition
    {
        public string id;
        public string displayName;
        public CosmeticKind kind;
        public int unlockLevel;
        public int softCurrencyCost;
        public bool premium;
        public Color fallbackColor;
    }

    public static class CosmeticCatalog
    {
        public static readonly CosmeticDefinition[] CoinSkins =
        {
            Coin("classic_coin", "Classic Coin", 1, 0, false, new Color(0.72f, 0.63f, 0.42f)),
            Coin("gold_coin", "Gold Coin", 3, 250, true, new Color(1f, 0.78f, 0.2f)),
            Coin("silver_coin", "Silver Coin", 2, 180, false, new Color(0.82f, 0.84f, 0.88f)),
            Coin("retro_turkish_coin", "Retro Turkish Coin", 5, 420, true, new Color(0.72f, 0.56f, 0.34f)),
            Coin("neon_coin", "Neon Coin", 7, 540, true, new Color(0.1f, 0.95f, 0.9f)),
            Coin("cyber_coin", "Cyber Coin", 9, 680, true, new Color(0.35f, 0.48f, 1f)),
            Coin("fire_coin", "Fire Coin", 11, 800, true, new Color(1f, 0.32f, 0.1f)),
            Coin("ice_coin", "Ice Coin", 11, 800, true, new Color(0.48f, 0.88f, 1f)),
            Coin("chrome_coin", "Chrome Coin", 13, 980, true, new Color(0.78f, 0.8f, 0.84f))
        };

        public static readonly CosmeticDefinition[] NailSkins =
        {
            Nail("classic_metal", "Classic Metal Nails", 1, 0, false, new Color(0.62f, 0.62f, 0.62f)),
            Nail("brass_nails", "Brass Nails", 2, 160, false, new Color(0.74f, 0.54f, 0.22f)),
            Nail("golden_nails", "Golden Nails", 4, 320, true, new Color(1f, 0.72f, 0.18f)),
            Nail("neon_pins", "Neon Pins", 6, 480, true, new Color(0.1f, 1f, 0.72f)),
            Nail("icy_pins", "Icy Pins", 8, 620, true, new Color(0.56f, 0.86f, 1f)),
            Nail("cyber_pins", "Cyber Pins", 10, 760, true, new Color(0.45f, 0.36f, 1f)),
            Nail("wooden_pegs", "Wooden Pegs", 3, 220, false, new Color(0.52f, 0.33f, 0.16f)),
            Nail("glowing_arena_pins", "Glowing Arena Pins", 12, 900, true, new Color(1f, 0.24f, 0.76f))
        };

        public static readonly CosmeticDefinition[] BoardThemes =
        {
            Board("classic_wood", "Classic Wooden Board", 1, 0, false, new Color(0.52f, 0.32f, 0.16f)),
            Board("dark_wood", "Dark Wood", 2, 180, false, new Color(0.18f, 0.11f, 0.07f)),
            Board("retro_coffeehouse", "Retro Coffeehouse Table", 4, 360, false, new Color(0.42f, 0.24f, 0.12f)),
            Board("neon_arena", "Neon Arena", 6, 520, true, new Color(0.08f, 0.1f, 0.16f)),
            Board("stadium_turf", "Stadium Turf", 5, 420, false, new Color(0.1f, 0.42f, 0.16f)),
            Board("marble_table", "Marble Table", 7, 620, true, new Color(0.8f, 0.78f, 0.72f)),
            Board("futuristic_arena", "Futuristic Arena", 9, 760, true, new Color(0.12f, 0.16f, 0.22f)),
            Board("ottoman_inspired", "Ottoman-Inspired Board", 10, 820, true, new Color(0.24f, 0.1f, 0.12f)),
            Board("street_football", "Street Football Board", 8, 680, true, new Color(0.22f, 0.22f, 0.2f))
        };

        public static float ResolveCoinRadius(CoinSizePreset preset, float customRadius = 0.22f)
        {
            return preset switch
            {
                CoinSizePreset.Small => 0.17f,
                CoinSizePreset.Large => 0.31f,
                CoinSizePreset.Custom => Mathf.Clamp(customRadius, 0.14f, 0.42f),
                _ => 0.22f
            };
        }

        private static CosmeticDefinition Coin(string id, string name, int level, int cost, bool premium, Color color) =>
            Create(id, name, CosmeticKind.CoinSkin, level, cost, premium, color);

        private static CosmeticDefinition Nail(string id, string name, int level, int cost, bool premium, Color color) =>
            Create(id, name, CosmeticKind.NailSkin, level, cost, premium, color);

        private static CosmeticDefinition Board(string id, string name, int level, int cost, bool premium, Color color) =>
            Create(id, name, CosmeticKind.BoardTheme, level, cost, premium, color);

        private static CosmeticDefinition Create(string id, string name, CosmeticKind kind, int level, int cost, bool premium, Color color)
        {
            return new CosmeticDefinition
            {
                id = id,
                displayName = name,
                kind = kind,
                unlockLevel = level,
                softCurrencyCost = cost,
                premium = premium,
                fallbackColor = color
            };
        }
    }
}

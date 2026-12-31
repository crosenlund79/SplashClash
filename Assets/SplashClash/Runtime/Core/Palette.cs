using UnityEngine;

namespace SplashClash
{
    /// <summary>
    /// Art bible. Style: glossy vinyl toys in a sunlit miniature backyard, everything rounded and slightly oversized.
    /// Mood: high morning sun, warm key, cool blue bounce. The world stays mid-saturated so the three team colours always win.
    /// </summary>
    public static class Palette
    {
        static Color H(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        public static readonly Color GrassLight = H("#A9C77E"), GrassDark = H("#97B86F"), Patio = H("#E4D6BD"), PoolFloor = H("#CDE9EE");
        public static readonly Color Wood = H("#C98F56"), WoodDark = H("#9A6638"), WoodPale = H("#E0B27C");
        public static readonly Color Cream = H("#FFF4DE"), White = H("#FBFAF5"), Ink = H("#22304A"), Rubber = H("#3A4256");
        public static readonly Color Hedge = H("#5E9C58"), HedgeLight = H("#7DB565"), Leaf = H("#6FB05C"), Trunk = H("#8C6242");
        public static readonly Color Sunny = H("#FFD23F"), Coral = H("#FF8A73"), Mint = H("#9FE0C3"), Sky = H("#8FD3F2"), Lilac = H("#BFA8E8");
        public static readonly Color Terracotta = H("#D17C54"), Roof = H("#C7654C"), Wall = H("#F3E3C6");
        public static readonly Color Skin1 = H("#F4C9A4"), Skin2 = H("#C98D62"), Skin3 = H("#8A5A3C"), Skin4 = H("#E8B088");
        public static readonly Color Water = H("#BFEBFF"), Danger = H("#FF5A4F"), Good = H("#58D68D");
        public static readonly Color SunLight = H("#FFF0D6"), AmbientSky = H("#A9CDF0"), AmbientEquator = H("#B9C6C4"), AmbientGround = H("#7E8466");

        public static readonly Color[] Team = { H("#12BFE6"), H("#FF9420"), H("#E3246B"), H("#7C4DF0"), H("#F2D90C"), H("#0E9E6E") };
        public static readonly Color[] TeamDark = { H("#0B7FA6"), H("#C8620A"), H("#9E1248"), H("#4B28AE"), H("#A88F00"), H("#06664A") };
        public static readonly Color[] TeamLight = { H("#9BEBFA"), H("#FFD196"), H("#FF9DBF"), H("#CDB8FF"), H("#FFF29A"), H("#92E8C8") };
        public static readonly Color Neutral = H("#D9DCD3");
        public static Color Skin(int i) { switch (i & 3) { case 0: return Skin1; case 1: return Skin2; case 2: return Skin3; default: return Skin4; } }
        public static Color Alpha(this Color c, float a) { c.a = a; return c; }
    }

    public static class Teams
    {
        public static readonly string[] Names = { "Tidal", "Citrus", "Razz", "Grape", "Lemon", "Clover" };
        /// <summary>The first three are teams; free-for-all gives every player a side of their own.</summary>
        public const int Max = 6;
        /// <summary>Icon drawn next to every team colour so the teams never rely on hue alone.</summary>
        public static readonly string[] Symbols = { "drop", "sun", "star", "diamond", "triangle", "clover" };
    }
}

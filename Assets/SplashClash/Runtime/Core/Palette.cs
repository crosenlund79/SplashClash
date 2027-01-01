using UnityEngine;

namespace SplashClash
{
    /// <summary>
    /// Art bible. Style: a real back garden on a hot day, slightly idealised: natural greens, weathered wood, clear water. Toys and team gear are the
    /// only saturated things in it, so guns, balloons and the three team colours always win.
    /// </summary>
    public static class Palette
    {
        static Color H(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        public static readonly Color GrassLight = H("#6C8246"), GrassDark = H("#61763E"), Patio = H("#C4B8A4"), PoolFloor = H("#A9DCE8");
        public static readonly Color Wood = H("#A98562"), WoodDark = H("#7C5F48"), WoodPale = H("#C9A985");
        public static readonly Color Cream = H("#FFF4DE"), White = H("#FBFAF5"), Ink = H("#22304A"), Rubber = H("#3A4256");
        public static readonly Color Hedge = H("#4D6B3A"), HedgeLight = H("#83984E"), Leaf = H("#637F3E"), Trunk = H("#84705C");
        public static readonly Color Sunny = H("#FFD23F"), Coral = H("#F27E62"), Mint = H("#7FCDB6"), Sky = H("#86C8EA"), Lilac = H("#AC97DB");
        public static readonly Color Terracotta = H("#B5694A"), Roof = H("#7D5A50"), Wall = H("#C9BFA8");
        public static readonly Color Skin1 = H("#F4C9A4"), Skin2 = H("#C98D62"), Skin3 = H("#8A5A3C"), Skin4 = H("#E8B088");
        public static readonly Color Water = H("#BFEBFF"), Danger = H("#FF5A4F"), Good = H("#58D68D");
        public static readonly Color SunLight = H("#FFF0D6"), AmbientSky = H("#A9CDF0"), AmbientEquator = H("#B9C6C4"), AmbientGround = H("#77805A");

        public static readonly Color[] Team = { H("#12BFE6"), H("#FF9420"), H("#E3246B"), H("#7C4DF0"), H("#F2D90C"), H("#0E9E6E") };
        public static readonly Color[] TeamDark = { H("#0B7FA6"), H("#C8620A"), H("#9E1248"), H("#4B28AE"), H("#A88F00"), H("#06664A") };
        public static readonly Color[] TeamLight = { H("#9BEBFA"), H("#FFD196"), H("#FF9DBF"), H("#CDB8FF"), H("#FFF29A"), H("#92E8C8") };
        public static readonly Color Olive = H("#767C55"), OliveDark = H("#525840"), Khaki = H("#B3A679"), Camo = H("#8D9068"), Webbing = H("#3F4535"), Canvas = H("#D8CBA6");
        public static readonly Color ToyYellow = H("#FFC21A"), ToyOrange = H("#FF7A1F"), ToyTeal = H("#12B3A6"), ToyRed = H("#F2483A"), ToyLime = H("#9AD12B"), ToyBlue = H("#2F7DE1");
        public static readonly Color Glass = H("#8FB3C4"), PoolTeal = H("#1FA3AE"), HoseGreen = H("#2E8B57");
        public static readonly Color[] Bloom = { H("#7D93E0"), H("#DE86B4"), H("#F1EFE4") };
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

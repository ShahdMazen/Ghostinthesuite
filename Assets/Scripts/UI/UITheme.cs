using UnityEngine;

namespace Ghost
{
    public static class UITheme
    {
        public static readonly Color BgVoid = new Color(0.039f, 0.071f, 0.090f, 1f);          
        public static readonly Color BgPanel = new Color(0.075f, 0.125f, 0.157f, 0.94f);      
        public static readonly Color BgCard = new Color(0.098f, 0.161f, 0.200f, 0.96f);       
        public static readonly Color BgElevated = new Color(0.141f, 0.224f, 0.271f, 0.98f);  
        public static readonly Color ButtonTeal = new Color(0.114f, 0.486f, 0.451f, 1f);     
        public static readonly Color BorderSteel = new Color(0.28f, 0.43f, 0.49f, 0.90f);
        public static readonly Color AccentCyan = new Color(0.369f, 0.918f, 0.831f, 1f);     
        public static readonly Color AccentCyanSoft = new Color(0.18f, 0.58f, 0.55f, 0.28f);
        public static readonly Color AccentAmber = new Color(0.965f, 0.769f, 0.325f, 1f);     
        public static readonly Color AccentRed = new Color(0.973f, 0.443f, 0.443f, 1f);       
        public static readonly Color AccentEmerald = new Color(0.431f, 0.906f, 0.718f, 1f);   

        public static readonly Color TextPrimary = new Color(0.973f, 0.984f, 0.992f, 1f);     
        public static readonly Color TextSecondary = new Color(0.847f, 0.906f, 0.933f, 1f);  
        public static readonly Color TextMuted = new Color(0.678f, 0.773f, 0.824f, 1f);       

        public static Color TierColor(Tier tier)
        {
            switch (tier)
            {
                case Tier.Easy: return AccentEmerald;
                case Tier.Hard: return AccentRed;
                default: return AccentAmber;
            }
        }

        public static Color DetectionColor(float detection)
        {
            if (detection >= 70f) return AccentRed;
            if (detection >= 40f) return AccentAmber;
            return AccentCyan;
        }
    }
}

using LastTranslator.Core.Glyphs;
using UnityEngine;

namespace LastTranslator.Glyphs
{
    /// <summary>그래픽 초안 탭의 팔레트 표.</summary>
    public static class Palette
    {
        public static readonly Color DeepNavy = Hex("#0B1A2B");     // 심해 남색
        public static readonly Color BaseGray = Hex("#8A949E");     // 기지 회색
        public static readonly Color Paper = Hex("#F2EFE8");        // 종이 흰색
        public static readonly Color ResonanceTeal = Hex("#3FD1C4"); // 공명 청록
        public static readonly Color LighthouseAmber = Hex("#FFB547"); // 등대 호박색

        public static Color Of(Tone tone)
        {
            switch (tone)
            {
                case Tone.Clear: return Hex("#FFFFFF");
                case Tone.Cloudy: return Hex("#9AA3AD");
                case Tone.Wish: return Hex("#6FA8FF");
                case Tone.Open: return Hex("#E8C15A");
                case Tone.Pain: return Hex("#E0564B");
                default: return Paper;
            }
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}

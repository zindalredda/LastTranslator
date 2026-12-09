using System;
using System.Collections.Generic;
using System.Linq;

namespace LastTranslator.Core.Glyphs
{
    /// <summary>
    /// 울림 하나 = 공명어 한 문장. 다섯 층이 순서 없이 동시에 울린다.
    /// 핵 두 개 = 겹침, 같은 핵 두 번 = 반복, 핵 + [고요] = 부정.
    /// </summary>
    [Serializable]
    public sealed class Utterance
    {
        public List<CoreGlyph> Cores = new List<CoreGlyph>();
        public List<Place> Places = new List<Place>();
        public Flow Flow = Flow.None;
        public int Intensity;          // ④ 세기 0(없음), 1~4. 4면 화면 전체가 미세하게 진동
        public Tone Tone = Tone.None;

        public bool IsNegation => Cores.Contains(CoreGlyph.Silence) && Cores.Count >= 2;
        public bool IsRepetition => Cores.Count >= 2 && Cores.Distinct().Count() == 1;

        /// <summary>
        /// [어울림]: [다름] + [모임] + 자리 "여기"와 "곁"을 동시에.
        /// 자리를 두 개 가질 수 있는 유일한 울림이며 진엔딩에서만 나온다.
        /// </summary>
        public bool IsHarmony =>
            Cores.Count == 2 &&
            Cores.Contains(CoreGlyph.Different) && Cores.Contains(CoreGlyph.Gather) &&
            Places.Count == 2 &&
            Places.Contains(Place.Here) && Places.Contains(Place.Near);

        /// <summary>문법 규칙 위반을 찾는다. 빈 문자열이면 올바른 울림.</summary>
        public string Validate()
        {
            if (Cores.Count == 0) return "핵이 없음 (필수)";
            if (Cores.Count > 2) return "핵은 최대 두 개까지 겹칠 수 있음";
            if (Places.Count == 0) return "자리가 없음 (필수)";
            if (Places.Count > 1 && !IsHarmony) return "하나의 울림에는 자리가 하나만 들어감 ([어울림] 제외)";
            if (Intensity < 0 || Intensity > 4) return "세기는 0~4";
            return string.Empty;
        }

        /// <summary>
        /// 퍼즐 정답 비교. 핵과 자리는 순서와 상관없이 같은 집합이면 같다.
        /// 정답 쪽에서 비워 둔 선택 층(흐름 None, 세기 0, 결 None)은 비교하지 않는다.
        /// </summary>
        public bool Matches(Utterance answer)
        {
            if (!SameMultiset(Cores, answer.Cores)) return false;
            if (!SameMultiset(Places, answer.Places)) return false;
            if (answer.Flow != Flow.None && Flow != answer.Flow) return false;
            if (answer.Intensity != 0 && Intensity != answer.Intensity) return false;
            if (answer.Tone != Tone.None && Tone != answer.Tone) return false;
            return true;
        }

        static bool SameMultiset<T>(List<T> a, List<T> b) =>
            a.Count == b.Count && a.OrderBy(x => x).SequenceEqual(b.OrderBy(x => x));

        /// <summary>바이블 조합 표기: [끝남] + 자리: 모두 + 흐름: 다가옴 + 세기 4 + 결: 아픔</summary>
        public override string ToString()
        {
            var parts = new List<string> { string.Join(" + ", Cores.Select(c => "[" + GlyphNames.Of(c) + "]")) };
            parts.Add("자리: " + string.Join("·", Places.Select(GlyphNames.Of)));
            if (Flow != Flow.None) parts.Add("흐름: " + GlyphNames.Of(Flow));
            if (Intensity > 0) parts.Add("세기 " + Intensity);
            if (Tone != Tone.None) parts.Add("결: " + GlyphNames.Of(Tone));
            return string.Join(" + ", parts);
        }
    }

    public static class GlyphNames
    {
        static readonly string[] CoreNames =
        {
            "있음", "끝남", "생겨남", "흩어짐", "모임",
            "빛", "소리", "울림", "고요", "닿음",
            "물", "움직임", "채움", "지킴", "부숨",
            "떨림", "따뜻함", "차가움", "두려움", "앎",
            "같음", "다름", "줌", "구함",
        };

        public static string Of(CoreGlyph c) => CoreNames[(int)c];

        public static string Of(Place p)
        {
            switch (p)
            {
                case Place.Here: return "여기";
                case Place.Near: return "곁";
                case Place.There: return "저기";
                default: return "모두";
            }
        }

        public static string Of(Flow f)
        {
            switch (f)
            {
                case Flow.Approach: return "다가옴";
                case Flow.Stay: return "머무름";
                case Flow.Spread: return "퍼짐";
                case Flow.Return: return "돌아옴";
                default: return "없음";
            }
        }

        public static string Of(Tone t)
        {
            switch (t)
            {
                case Tone.Clear: return "맑음";
                case Tone.Cloudy: return "흐림";
                case Tone.Wish: return "바람";
                case Tone.Open: return "열림";
                case Tone.Pain: return "아픔";
                default: return "없음";
            }
        }
    }
}

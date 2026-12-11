using System.Collections.Generic;
using System.Linq;
using LastTranslator.Core.Glyphs;
using LastTranslator.Story;

namespace LastTranslator.Glyphs
{
    public enum LexiconSection { Core, Place, Flow, Intensity, Tone, Special }

    /// <summary>도감 한 칸. 뜻은 설정 바이블 「공명어」 표를 옮긴 것.</summary>
    public sealed class LexiconEntry
    {
        public string Key;
        public LexiconSection Section;
        public string Name;      // [빛], 여기, 다가옴 ...
        public string Family;    // 감각 계열, 닫힌 원 ...
        public string Meaning;
        public Utterance Sample; // 도감에서 그려 보일 울림
    }

    /// <summary>
    /// 공명어 도감. 연구소의 공명어 사전(정우의 기록)이라 핵·자리·흐름·세기·결은 처음부터 모양과 뜻을 찾아볼 수 있다.
    /// 플레이어는 퍼즐에서 문양의 모양을 도감과 맞춰 보며 뜻을 읽는다 (문양 아래 표기는 없다).
    /// 특수 울림(부정, [어울림])은 직접 해독하기 전에는 도감에 나오지 않는다.
    /// 퍼즐에서 울림을 해독하면(PuzzlePresenter) 그 울림의 층을 모두 "해원이 해독함"으로 기록한다.
    /// 기록은 회차를 넘어 남는다 (MetaProgress).
    /// </summary>
    public static class Lexicon
    {
        public static string Key(CoreGlyph c) => "core:" + c;
        public static string Key(Place p) => "place:" + p;
        public static string Key(Flow f) => "flow:" + f;
        public static string Key(Tone t) => "tone:" + t;
        public static string IntensityKey(int n) => "intensity:" + n;
        public const string NegationKey = "special:Negation";
        public const string HarmonyKey = "special:Harmony";

        static List<LexiconEntry> _all;

        public static IReadOnlyList<LexiconEntry> All => _all ?? (_all = Build());

        public static IEnumerable<LexiconEntry> In(LexiconSection s) => All.Where(e => e.Section == s);

        public static int LearnedCount => All.Count(e => MetaProgress.Word(e.Key) != null);

        public static bool IsLearned(LexiconEntry e) => MetaProgress.Word(e.Key) != null;

        /// <summary>도감에서 모양과 뜻을 볼 수 있는가. 특수 울림만 해독한 뒤에 보인다.</summary>
        public static bool IsVisible(LexiconEntry e) => e.Section != LexiconSection.Special || IsLearned(e);

        public static int LearnedIn(LexiconSection s) => In(s).Count(e => MetaProgress.Word(e.Key) != null);

        /// <summary>울림 하나를 해독했다. 새로 알게 된 칸 수를 돌려준다.</summary>
        public static int Learn(Utterance u, int chapter, string example)
        {
            int added = 0;
            foreach (var key in KeysOf(u))
                if (MetaProgress.LearnWord(key, chapter, example)) added++;
            return added;
        }

        /// <summary>
        /// Ink 태그 "# learn: Arise Silence All Stay = 아무것도 새로 생기지 않아." 를 읽는다.
        /// 낱말은 CoreGlyph / Place / Flow / Tone 이름, 숫자는 세기. 울림 여럿은 / 로 나눈다.
        /// </summary>
        public static bool TryParse(string spec, out List<Utterance> utterances, out string example)
        {
            utterances = new List<Utterance>();
            example = "";
            if (string.IsNullOrWhiteSpace(spec)) return false;
            int bar = spec.IndexOf('=');
            if (bar >= 0)
            {
                example = spec.Substring(bar + 1).Trim();
                spec = spec.Substring(0, bar);
            }
            foreach (var part in spec.Split('/'))
            {
                var u = new Utterance();
                foreach (var word in part.Split(new[] { ' ', ',', '+' }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    // 숫자를 먼저 본다: Enum.TryParse는 "3"도 enum 값으로 받아 버린다
                    if (int.TryParse(word, out int n)) u.Intensity = n;
                    else if (System.Enum.TryParse(word, out CoreGlyph c)) u.Cores.Add(c);
                    else if (System.Enum.TryParse(word, out Place p)) u.Places.Add(p);
                    else if (System.Enum.TryParse(word, out Flow f) && f != Flow.None) u.Flow = f;
                    else if (System.Enum.TryParse(word, out Tone t) && t != Tone.None) u.Tone = t;
                    else return false;
                }
                if (u.Validate().Length > 0) return false;
                utterances.Add(u);
            }
            return utterances.Count > 0;
        }

        public static IEnumerable<string> KeysOf(Utterance u)
        {
            foreach (var c in u.Cores.Distinct()) yield return Key(c);
            foreach (var p in u.Places.Distinct()) yield return Key(p);
            if (u.Flow != Flow.None) yield return Key(u.Flow);
            if (u.Intensity > 0) yield return IntensityKey(u.Intensity);
            if (u.Tone != Tone.None) yield return Key(u.Tone);
            if (u.IsNegation && !u.IsRepetition) yield return NegationKey;
            if (u.IsHarmony) yield return HarmonyKey;
        }

        // ── 표 ─────────────────────────────

        static List<LexiconEntry> Build()
        {
            var list = new List<LexiconEntry>();

            void Core(CoreGlyph c, string family, string meaning) => list.Add(new LexiconEntry
            {
                Key = Key(c), Section = LexiconSection.Core, Name = "[" + GlyphNames.Of(c) + "]",
                Family = family + " 계열 핵", Meaning = meaning,
                Sample = new Utterance { Cores = { c }, Places = { Place.All } },
            });

            // 순서는 CoreGlyph enum 순서 (바이블 표에서 [울림]만 관계 계열 끝에 있다)
            Core(CoreGlyph.Exist, "존재", "존재, 살아 있음, 머무름");
            Core(CoreGlyph.End, "존재", "죽음, 소멸, 마무리, 멈춤");
            Core(CoreGlyph.Arise, "존재", "탄생, 시작, 새로운 것, 창조");
            Core(CoreGlyph.Scatter, "존재", "분리, 쪼개짐, 떠남, 상처");
            Core(CoreGlyph.Gather, "존재", "합쳐짐, 함께함, 하나 됨");
            Core(CoreGlyph.Light, "감각", "봄, 앎의 시작, 드러남");
            Core(CoreGlyph.Sound, "감각", "말, 노래, 신호, 부름");
            Core(CoreGlyph.Echo, "관계", "공명어 자체, 존재의 노래, 코러스");
            Core(CoreGlyph.Silence, "감각", "침묵, 부재, 쉼. 다른 핵에 겹치면 부정이 된다");
            Core(CoreGlyph.Touch, "감각", "만짐, 접촉, 만남, 전달");
            Core(CoreGlyph.Water, "감각", "바다, 흐르는 것, 생명의 근원");
            Core(CoreGlyph.Motion, "움직임", "이동, 행동, 변화");
            Core(CoreGlyph.Fill, "움직임", "먹음, 배고픔, 필요, 결핍");
            Core(CoreGlyph.Guard, "움직임", "보호, 방어, 막음");
            Core(CoreGlyph.Break, "움직임", "파괴, 공격, 해침");
            Core(CoreGlyph.Tremble, "마음", "감정 일반, 흔들림");
            Core(CoreGlyph.Warmth, "마음", "기쁨, 호의, 다정함");
            Core(CoreGlyph.Cold, "마음", "슬픔, 거리감, 경계");
            Core(CoreGlyph.Fear, "마음", "공포, 위험, 피하고 싶음");
            Core(CoreGlyph.Know, "마음", "이해, 기억, 믿음");
            Core(CoreGlyph.Same, "관계", "동일함, 공명, 동의");
            Core(CoreGlyph.Different, "관계", "차이, 낯섦, 새로움");
            Core(CoreGlyph.Give, "관계", "선물, 교환, 나눔");
            Core(CoreGlyph.Seek, "관계", "요청, 원함, 찾음");

            void PlaceEntry(Place p, string shape, string meaning) => list.Add(new LexiconEntry
            {
                Key = Key(p), Section = LexiconSection.Place, Name = GlyphNames.Of(p),
                Family = "자리 · " + shape, Meaning = meaning,
                Sample = new Utterance { Cores = { CoreGlyph.Exist }, Places = { p } },
            });
            PlaceEntry(Place.Here, "닫힌 원", "울림이 나오는 곳 근처.\n사람들은 흔히 \"나, 우리\"로 옮긴다.");
            PlaceEntry(Place.Near, "열린 원", "울림이 닿는 곳 근처.\n사람들은 흔히 \"너, 당신, 너희\"로 옮긴다.");
            PlaceEntry(Place.There, "점선 원", "멀리 떨어진 곳.\n사람들은 흔히 \"그, 그들\"로 옮긴다.");
            PlaceEntry(Place.All, "테두리 없음", "경계 없이 전체. 모든 존재, 세상.");

            void FlowEntry(Flow f, string shape, string meaning) => list.Add(new LexiconEntry
            {
                Key = Key(f), Section = LexiconSection.Flow, Name = GlyphNames.Of(f),
                Family = "흐름 · " + shape, Meaning = meaning,
                Sample = new Utterance { Cores = { CoreGlyph.Exist }, Places = { Place.Here }, Flow = f },
            });
            FlowEntry(Flow.Approach, "안으로 휘는 곡선", "이쪽으로 옴. 곧 일어날 일.");
            FlowEntry(Flow.Stay, "원을 도는 곡선", "제자리에 있음. 지금.");
            FlowEntry(Flow.Spread, "밖으로 휘는 곡선", "저쪽으로 감. 앞으로 계속됨.");
            FlowEntry(Flow.Return, "끝이 말린 곡선", "되돌아옴. 기억, 이미 일어난 일.");

            void IntensityEntry(int n, string rings, string meaning) => list.Add(new LexiconEntry
            {
                Key = IntensityKey(n), Section = LexiconSection.Intensity, Name = "세기 " + n,
                Family = "세기 · " + rings, Meaning = meaning,
                Sample = new Utterance { Cores = { CoreGlyph.Exist }, Places = { Place.All }, Intensity = n },
            });
            IntensityEntry(1, "고리 하나", "조금, 희미하게, 사소한.");
            IntensityEntry(2, "고리 둘", "보통.");
            IntensityEntry(3, "고리 셋", "크게, 많이, 중요한.");
            IntensityEntry(4, "고리 넷", "가득, 전부, 되돌릴 수 없는.\n코러스에게도 무거운 말이라 들으면 화면 전체가 떨린다.");

            void ToneEntry(Tone t, string look, string meaning) => list.Add(new LexiconEntry
            {
                Key = Key(t), Section = LexiconSection.Tone, Name = GlyphNames.Of(t),
                Family = "결 · " + look, Meaning = meaning,
                Sample = new Utterance { Cores = { CoreGlyph.Touch }, Places = { Place.Near }, Tone = t },
            });
            ToneEntry(Tone.Clear, "흰색, 멈춰 또렷함", "확실함. 그렇다고 말한다.");
            ToneEntry(Tone.Cloudy, "회색, 옅어졌다 짙어짐", "추측. 그런 것 같다고 말한다.");
            ToneEntry(Tone.Wish, "푸른색, 둥실 떠오름", "소망. 그러기를 바란다.");
            ToneEntry(Tone.Open, "금색, 떨다가 뚝 멈춤", "물음. 끝을 열어 둔다.");
            ToneEntry(Tone.Pain, "붉은색, 날카롭게 움찔", "고통. 아프다고 말한다.");

            list.Add(new LexiconEntry
            {
                Key = NegationKey, Section = LexiconSection.Special, Name = "부정",
                Family = "겹침 · 핵 + [고요]",
                Meaning = "핵에 [고요]를 겹치면 그 핵이 없다는 뜻이 된다.\n[고요]는 반투명한 받침으로 그려진다.",
                Sample = new Utterance { Cores = { CoreGlyph.End, CoreGlyph.Silence }, Places = { Place.Here } },
            });
            list.Add(new LexiconEntry
            {
                Key = HarmonyKey, Section = LexiconSection.Special, Name = "[어울림]",
                Family = "특수 울림 · [다름] + [모임] + 자리 여기·곁",
                Meaning = "자리를 두 개 가지는 유일한 울림.\n다르지만, 곁에 있음.",
                Sample = new Utterance
                {
                    Cores = { CoreGlyph.Different, CoreGlyph.Gather },
                    Places = { Place.Here, Place.Near }, Tone = Tone.Wish,
                },
            });
            return list;
        }

        // ── 해석 노트: 고른 층을 이어 한 문장으로 ─────────────────────────────

        /// <summary>
        /// 고른 층을 사전 뜻대로 이어 붙인 직역. 퍼즐 선택지와 같은 말투("빛이 곁으로 다가온다").
        /// 결은 말끝을 바꾼다: 흐림 → ~것 같다, 바람 → ~기를 바란다, 열림 → ~는가?, 아픔 → 아프게 ~.
        /// </summary>
        public static string Reading(Utterance u)
        {
            if (Localization.Loc.English) return ReadingEnglish(u);
            if (u.Cores.Count == 0) return "핵을 하나 고르면 문장이 된다.";

            bool negation = u.IsNegation && !u.IsRepetition;
            string subject;
            if (negation)
                subject = Name(u.Cores.First(c => c != CoreGlyph.Silence));
            else if (u.IsRepetition)
                subject = Name(u.Cores[0]) + ", 또 " + Name(u.Cores[0]);
            else if (u.Cores.Count == 2)
                subject = Name(u.Cores[0]) + (HasBatchim(Name(u.Cores[0])) ? "과 " : "와 ") + Name(u.Cores[1]) + "의 겹침";
            else
                subject = Name(u.Cores[0]);
            subject = WithParticle(subject);

            string place = PlacePhrase(u.Places, negation ? Flow.None : u.Flow);
            string amount = u.Intensity == 1 ? "조금" : u.Intensity == 3 ? "크게" : u.Intensity == 4 ? "가득" : "";
            string verb = Verb(negation ? -1 : (int)u.Flow, u.Tone);

            var parts = new List<string>();
            if (place.Length > 0) parts.Add(place);
            parts.Add(subject);
            if (amount.Length > 0) parts.Add(amount);
            parts.Add(verb);
            return string.Join(" ", parts);
        }

        static string Name(CoreGlyph c) => GlyphNames.Of(c);

        // ── 영어 직역 ("Light approaches near") ─────────────────────
        static string En(string ko) => Localization.Loc.T(ko);

        static string ReadingEnglish(Utterance u)
        {
            if (u.Cores.Count == 0) return En("핵을 하나 고르면 문장이 된다.");
            bool negation = u.IsNegation && !u.IsRepetition;
            string subject;
            if (negation) subject = En(Name(u.Cores.First(c => c != CoreGlyph.Silence)));
            else if (u.IsRepetition) subject = En(Name(u.Cores[0])) + ", and " + En(Name(u.Cores[0])) + " again";
            else if (u.Cores.Count == 2) subject = "the overlap of " + En(Name(u.Cores[0])) + " and " + En(Name(u.Cores[1]));
            else subject = En(Name(u.Cores[0]));

            string where = string.Join(" and ", u.Places.Select(PlaceWord));
            string amount = u.Intensity == 1 ? " a little" : u.Intensity == 3 ? " greatly" : u.Intensity == 4 ? " in full" : "";
            string sentence;
            if (negation)
            {
                string tail = (where.Length > 0 ? " " + where : "") + amount;
                switch (u.Tone)
                {
                    case Tone.Cloudy: sentence = "there seems to be no " + subject + tail; break;
                    case Tone.Wish: sentence = "may there be no " + subject + tail; break;
                    case Tone.Open: sentence = "is there no " + subject + tail + "?"; break;
                    case Tone.Pain: sentence = "there is no " + subject + tail + ", and it hurts"; break;
                    default: sentence = "there is no " + subject + tail; break;
                }
            }
            else
            {
                string verb = VerbEnglish(u.Flow, u.Tone);
                string place = where.Length == 0 ? "" : " " + PlacePrep(u.Flow, u.Places) + where;
                sentence = subject + " " + verb + place + amount;
                if (u.Tone == Tone.Open) sentence += "?";
                else if (u.Tone == Tone.Pain) sentence += ", painfully";
            }
            return char.ToUpperInvariant(sentence[0]) + sentence.Substring(1);
        }

        static string PlaceWord(Place p) => p == Place.All ? "all" : En(GlyphNames.Of(p)).ToLowerInvariant();

        static string PlacePrep(Flow flow, List<Place> places)
        {
            bool all = places.Count == 1 && places[0] == Place.All;
            switch (flow)
            {
                case Flow.Spread: return all ? "to " : "from ";
                case Flow.Approach: return "";
                case Flow.Return: return "to ";
                default: return all ? "for " : "";
            }
        }

        static string VerbEnglish(Flow flow, Tone tone)
        {
            string[] f;
            switch (flow)
            {
                case Flow.Stay: f = new[] { "stays now", "seems to stay now", "wishes to stay now" }; break;
                case Flow.Approach: f = new[] { "approaches", "seems to approach", "wishes to approach" }; break;
                case Flow.Spread: f = new[] { "spreads", "seems to spread", "wishes to spread" }; break;
                case Flow.Return: f = new[] { "returned", "seems to have returned", "wishes to return" }; break;
                default: f = new[] { "is", "seems to be", "wishes to be" }; break;
            }
            return tone == Tone.Cloudy ? f[1] : tone == Tone.Wish ? f[2] : f[0];
        }

        static bool HasBatchim(string word)
        {
            char last = word[word.Length - 1];
            return last >= 0xAC00 && last <= 0xD7A3 && (last - 0xAC00) % 28 != 0;
        }

        static string WithParticle(string word) => word + (HasBatchim(word) ? "이" : "가");

        static string PlacePhrase(List<Place> places, Flow flow)
        {
            if (places.Count == 0) return "";
            string where = string.Join(" ", places.Select((p, i) => i < places.Count - 1 ? GlyphNames.Of(p) + "와" : GlyphNames.Of(p)));
            if (places.Count == 1 && places[0] == Place.All)
                return flow == Flow.Spread ? "모두에게로" : "모두에게";
            switch (flow)
            {
                case Flow.Approach:
                case Flow.Return: return where + (where.EndsWith("곁") ? "으로" : "로");
                case Flow.Spread: return where + "에서";
                default: return where + "에";
            }
        }

        // 흐름별 말끝: [기본, 흐림, 바람, 열림]. -1 = 부정
        static readonly Dictionary<int, string[]> Verbs = new Dictionary<int, string[]>
        {
            { -1, new[] { "없다", "없는 것 같다", "없기를 바란다", "없는가?" } },
            { (int)Flow.None, new[] { "있다", "있는 것 같다", "있기를 바란다", "있는가?" } },
            { (int)Flow.Stay, new[] { "지금 머문다", "지금 머무는 것 같다", "지금 머물기를 바란다", "지금 머무는가?" } },
            { (int)Flow.Approach, new[] { "다가온다", "다가오는 것 같다", "다가오기를 바란다", "다가오는가?" } },
            { (int)Flow.Spread, new[] { "퍼져 간다", "퍼져 가는 것 같다", "퍼져 가기를 바란다", "퍼져 가는가?" } },
            { (int)Flow.Return, new[] { "되돌아왔다", "되돌아온 것 같다", "되돌아오기를 바란다", "되돌아왔는가?" } },
        };

        static string Verb(int flow, Tone tone)
        {
            var forms = Verbs[flow];
            switch (tone)
            {
                case Tone.Cloudy: return forms[1];
                case Tone.Wish: return forms[2];
                case Tone.Open: return forms[3];
                case Tone.Pain: return flow == -1 ? "없어서 아프다" : "아프게 " + forms[0];
                default: return forms[0];
            }
        }

        public static string SectionLabel(LexiconSection s)
        {
            switch (s)
            {
                case LexiconSection.Core: return "핵";
                case LexiconSection.Place: return "자리";
                case LexiconSection.Flow: return "흐름";
                case LexiconSection.Intensity: return "세기";
                case LexiconSection.Tone: return "결";
                default: return "특수";
            }
        }
    }
}

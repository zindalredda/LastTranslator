using System;
using System.Collections.Generic;
using System.Linq;
using LastTranslator.Core.Glyphs;
using UnityEngine;

namespace LastTranslator.Puzzle
{
    /// <summary>
    /// 무한 해독 (엔딩을 하나라도 본 뒤 시작 화면에서 열린다).
    /// 울림을 무작위로 짓고, 그 울림에서 층 하나(높은 단계에서는 둘)를 바꾼 울림의 직역을 오답으로 섞는다.
    /// 연속으로 맞힐수록 층이 늘어난다: 핵·자리 → 흐름 → 세기 → 결 → 부정(받침) → 겹침, 선택지 3 → 4 → 5개.
    /// 정답과 오답은 모두 Lexicon.Reading으로 만들어서, 퍼즐의 말투와 도감의 뜻풀이가 어긋나지 않는다.
    /// </summary>
    public static class EndlessPuzzles
    {
        public const string Id = "endless";
        public const string Quit = "quit";

        static readonly CoreGlyph[] Cores =
            ((CoreGlyph[])Enum.GetValues(typeof(CoreGlyph))).Where(c => c != CoreGlyph.Silence).ToArray();
        static readonly Place[] Places = { Place.Here, Place.Near, Place.There, Place.All };
        static readonly Flow[] Flows = { Flow.Approach, Flow.Stay, Flow.Spread, Flow.Return };
        // 세기 2와 결 "맑음"은 직역에 말이 붙지 않아 "없음"과 구별되지 않으므로 쓰지 않는다
        static readonly int[] Intensities = { 1, 3, 4 };
        static readonly Tone[] Tones = { Tone.Cloudy, Tone.Wish, Tone.Open, Tone.Pain };

        public static int OptionCount(int level) => level < 5 ? 3 : level < 12 ? 4 : 5;

        /// <summary>level = 지금까지 연속으로 맞힌 수. status는 퍼즐 왼쪽 메모 자리에 보인다.</summary>
        public static PuzzleDefinition Make(int level, System.Random rng, string status, out string answer)
        {
            Utterance u = Build(level, rng);
            answer = Glyphs.Lexicon.Reading(u);
            var options = new List<DecodeOption> { new DecodeOption { text = answer, result = "solved", feedback = "" } };
            var seen = new HashSet<string> { answer };
            int want = OptionCount(level);
            for (int tries = 0; options.Count < want && tries < 300; tries++)
            {
                int changes = level >= 15 && rng.NextDouble() < 0.4 ? 2 : 1;
                var m = Mutate(u, rng, changes);
                if (!string.IsNullOrEmpty(m.Validate())) continue;
                string reading = Glyphs.Lexicon.Reading(m);
                if (seen.Add(reading)) options.Add(new DecodeOption { text = reading, result = "missed", feedback = "" });
            }

            var p = ScriptableObject.CreateInstance<PuzzleDefinition>();
            p.name = p.id = Id;
            p.chapter = 0;
            p.kind = PuzzleKind.Decode;
            p.utterance = u;
            p.prompt = status;
            p.hint = "";
            p.options = options.ToArray();
            p.giveUpLabel = "그만두기";
            p.giveUpResult = Quit;
            return p;
        }

        static Utterance Build(int level, System.Random rng)
        {
            var u = new Utterance
            {
                Cores = new List<CoreGlyph> { Pick(Cores, rng) },
                Places = new List<Place> { Pick(Places, rng) },
            };
            bool overlap = level >= 8 && rng.NextDouble() < Math.Min(0.45, 0.05 + 0.025 * level);
            bool negation = !overlap && level >= 6 && rng.NextDouble() < 0.3;
            if (overlap)
            {
                CoreGlyph second;
                do second = Pick(Cores, rng); while (second == u.Cores[0]);
                u.Cores.Add(second);
            }
            if (negation) u.Cores.Add(CoreGlyph.Silence);
            // 부정의 직역은 흐름을 읽지 않는다 ("~이 없다"). 문양과 뜻이 어긋나지 않게 흐름을 붙이지 않는다
            if (!negation && level >= 1 && rng.NextDouble() < Math.Min(0.9, 0.3 + 0.08 * level)) u.Flow = Pick(Flows, rng);
            if (level >= 3 && rng.NextDouble() < Math.Min(0.8, 0.1 + 0.07 * level)) u.Intensity = Pick(Intensities, rng);
            if (level >= 4 && rng.NextDouble() < Math.Min(0.85, 0.1 + 0.07 * level)) u.Tone = Pick(Tones, rng);
            return u;
        }

        enum Layer { Core, Place, Flow, Intensity, Tone, Negation }

        /// <summary>층 changes개를 다른 값으로 바꾼 사본. 울림에 들어 있는 층을 더 자주 바꾼다(헷갈리게).</summary>
        static Utterance Mutate(Utterance src, System.Random rng, int changes)
        {
            var u = Copy(src);
            bool negation = u.IsNegation;
            var pool = new List<Layer> { Layer.Core, Layer.Place, Layer.Place };
            if (!negation) pool.Add(Layer.Flow);
            if (u.Flow != Flow.None) pool.Add(Layer.Flow);
            pool.Add(Layer.Intensity);
            if (u.Intensity != 0) pool.Add(Layer.Intensity);
            pool.Add(Layer.Tone);
            if (u.Tone != Tone.None) { pool.Add(Layer.Tone); pool.Add(Layer.Tone); }
            if (negation || u.Cores.Count == 1) pool.Add(Layer.Negation);
            if (negation) pool.Add(Layer.Negation);

            var done = new HashSet<Layer>();
            for (int k = 0; k < 20 && done.Count < changes; k++)
            {
                var layer = Pick(pool, rng);
                if (!done.Add(layer)) continue;
                switch (layer)
                {
                    case Layer.Core:
                        int i = u.Cores.FindIndex(c => c != CoreGlyph.Silence);
                        CoreGlyph c2;
                        do c2 = Pick(Cores, rng); while (u.Cores.Contains(c2));
                        u.Cores[i] = c2;
                        break;
                    case Layer.Place:
                        u.Places[0] = Pick(Places.Where(p => p != u.Places[0]).ToArray(), rng);
                        break;
                    case Layer.Flow:
                        if (u.IsNegation) { done.Remove(layer); break; }
                        u.Flow = Pick(Flows.Append(Flow.None).Where(f => f != u.Flow).ToArray(), rng);
                        break;
                    case Layer.Intensity:
                        u.Intensity = Pick(Intensities.Append(0).Where(n => n != u.Intensity).ToArray(), rng);
                        break;
                    case Layer.Tone:
                        u.Tone = Pick(Tones.Append(Tone.None).Where(t => t != u.Tone).ToArray(), rng);
                        break;
                    case Layer.Negation:
                        if (u.IsNegation) u.Cores.Remove(CoreGlyph.Silence);
                        else { u.Cores.Add(CoreGlyph.Silence); u.Flow = Flow.None; }
                        break;
                }
            }
            return u;
        }

        static Utterance Copy(Utterance u) => new Utterance
        {
            Cores = new List<CoreGlyph>(u.Cores),
            Places = new List<Place>(u.Places),
            Flow = u.Flow,
            Intensity = u.Intensity,
            Tone = u.Tone,
        };

        static T Pick<T>(IReadOnlyList<T> items, System.Random rng) => items[rng.Next(items.Count)];
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastTranslator.Tests
{
    /// <summary>
    /// 대본(main.json)을 처음부터 끝까지 무작위로 수백 번 돌려 본다.
    /// 막다른 길(엔딩 없이 선택지가 끝남), 무한 반복, 없는 퍼즐 id, 빈 화자 태그를 잡는다.
    /// 엔딩 다섯 개가 모두 나오는지도 본다 (E는 드물어 판수를 넉넉히 둔다).
    /// Window → General → Test Runner → EditMode → Run All. Ink를 고친 뒤 돌린다.
    /// </summary>
    public sealed class ScriptPlaythroughTests
    {
        const string JsonPath = "Assets/_Project/Ink/main.json";
        const string PuzzleFolder = "Assets/_Project/ScriptableObjects/Puzzles";
        const int Runs = 600;

        sealed class Result
        {
            public readonly Dictionary<string, int> Endings = new Dictionary<string, int>();
            public readonly List<string> Problems = new List<string>();
        }

        static Result _result;

        static Result Play()
        {
            if (_result != null) return _result;
            var json = File.ReadAllText(JsonPath);
            var puzzles = new HashSet<string>(Directory.GetFiles(PuzzleFolder, "*.asset").Select(Path.GetFileNameWithoutExtension));
            var rng = new System.Random(7);
            var r = new Result();
            for (int run = 0; run < Runs; run++)
            {
                var story = new Ink.Runtime.Story(json) { allowExternalFunctionFallbacks = true };
                story.BindExternalFunction("in_game", () => true, true);
                story.BindExternalFunction("replay", () => false, true);
                story.BindExternalFunction("seen_ending", (string id) => false, true);
                string ending = null;
                int steps = 0;
                while (steps++ < 5000)
                {
                    while (story.canContinue)
                    {
                        story.Continue();
                        foreach (var tag in story.currentTags)
                        {
                            int colon = tag.IndexOf(':');
                            if (colon < 0) continue;
                            string key = tag.Substring(0, colon).Trim(), value = tag.Substring(colon + 1).Trim();
                            if (key == "ending") ending = value;
                            else if (key == "speaker" && value.Length == 0) Add(r, "빈 화자 태그");
                            else if (key == "puzzle")
                            {
                                if (!puzzles.Contains(value)) Add(r, $"퍼즐 에셋이 없음: {value}");
                                story.variablesState["puzzle_result"] = PuzzleResult(value, rng);
                            }
                            else if (key == "input") story.variablesState["input_text"] = rng.Next(2) == 0 ? "지안" : "";
                        }
                    }
                    if (story.currentChoices.Count == 0) break;
                    story.ChooseChoiceIndex(rng.Next(story.currentChoices.Count));
                }
                if (steps >= 5000) Add(r, "선택이 5000번을 넘음 (무한 반복?)");
                if (ending == null) Add(r, "엔딩 없이 끝남");
                else r.Endings[ending] = r.Endings.TryGetValue(ending, out int n) ? n + 1 : 1;
            }
            Debug.Log("[대본 검사] " + string.Join(", ", r.Endings.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value * 100f / Runs:0.0}%")));
            return _result = r;
        }

        static string PuzzleResult(string id, System.Random rng)
        {
            switch (id)
            {
                case "p02": return "we";
                case "p11": return new[] { "death", "merge", "both" }[rng.Next(3)];
                case "p12": return "Scatter";
                case "p13c":
                case "p14": return rng.Next(4) == 0 ? "gave_up" : "solved";
                default: return "correct";
            }
        }

        static void Add(Result r, string problem)
        {
            if (!r.Problems.Contains(problem)) r.Problems.Add(problem);
        }

        [Test]
        public void EveryRunReachesAnEndingWithoutProblems()
        {
            var r = Play();
            Assert.IsEmpty(r.Problems, string.Join("\n", r.Problems));
        }

        /// <summary>
        /// 장 선택: 2~5장 첫머리(chN_start 첫 줄 직후 상태)에서 ChoosePathString으로 다시 시작해 엔딩까지 간다 (StoryRunner.BeginAtKnot과 같게).
        /// 갈림길 흐름도: 고른 선택지의 targetPath가 방문 기록에 남는지도 본다 (MetaProgress.CreditEnding이 이것으로 판단).
        /// </summary>
        [Test]
        public void ChapterStartsPlayToAnEnding()
        {
            var json = File.ReadAllText(JsonPath);
            Ink.Runtime.Story Make()
            {
                var st = new Ink.Runtime.Story(json) { allowExternalFunctionFallbacks = true };
                st.BindExternalFunction("in_game", () => true, true);
                st.BindExternalFunction("replay", () => false, true);
                st.BindExternalFunction("seen_ending", (string id) => false, true);
                return st;
            }
            var rng = new System.Random(11);
            var starts = new Dictionary<int, string>();
            for (int run = 0; run < 20 && starts.Count < 4; run++)
            {
                var story = Make();
                PlayOut(story, rng, (st, chapter) => { if (chapter >= 2 && !starts.ContainsKey(chapter)) starts[chapter] = st.state.ToJson(); });
            }
            Assert.AreEqual(4, starts.Count, "2~5장 첫머리에 모두 닿지 못함");
            foreach (var kv in starts)
                for (int run = 0; run < 15; run++)
                {
                    var story = Make();
                    story.state.LoadJson(kv.Value);
                    story.ChoosePathString($"ch{kv.Key}_start");
                    string ending = PlayOut(story, rng, null);
                    Assert.IsNotNull(ending, $"{kv.Key}장 첫머리에서 다시 시작했는데 엔딩에 닿지 못함");
                }
        }

        /// <summary>무작위로 끝까지 돈다. onChapterStart는 장 첫머리 첫 줄 직후에 부른다. 고른 선택지가 방문 기록에 남는지 확인한다.</summary>
        static string PlayOut(Ink.Runtime.Story story, System.Random rng, Action<Ink.Runtime.Story, int> onChapterStart)
        {
            string ending = null, knot = "";
            var taken = new List<string>();
            for (int steps = 0; steps < 5000; steps++)
            {
                while (story.canContinue)
                {
                    story.Continue();
                    if (onChapterStart != null && story.state.callstackDepth == 1)
                    {
                        string path = story.state.currentPathString;
                        if (string.IsNullOrEmpty(path) && story.currentChoices.Count > 0) path = story.currentChoices[0].sourcePath;
                        if (!string.IsNullOrEmpty(path) && char.IsLetter(path[0]))
                        {
                            int dot = path.IndexOf('.');
                            string k = dot < 0 ? path : path.Substring(0, dot);
                            int chapter = Convert.ToInt32(story.variablesState["chapter"]);
                            if (k != knot && k == $"ch{chapter}_start") onChapterStart(story, chapter);
                            knot = k;
                        }
                    }
                    foreach (var tag in story.currentTags)
                    {
                        int colon = tag.IndexOf(':');
                        if (colon < 0) continue;
                        string key = tag.Substring(0, colon).Trim(), value = tag.Substring(colon + 1).Trim();
                        if (key == "ending") ending = value;
                        else if (key == "puzzle") story.variablesState["puzzle_result"] = PuzzleResult(value, rng);
                        else if (key == "input") story.variablesState["input_text"] = rng.Next(2) == 0 ? "지안" : "";
                    }
                }
                if (story.currentChoices.Count == 0) break;
                var choice = story.currentChoices[rng.Next(story.currentChoices.Count)];
                string target = choice.targetPath.componentsString;
                story.ChooseChoiceIndex(choice.index);
                taken.Add(target);
            }
            // 방문 기록은 그 자리를 실제로 지날 때 오른다: 끝까지 간 뒤에 본다
            foreach (var t in taken)
                Assert.Greater(story.state.VisitCountAtPathString(t), 0, $"고른 선택지가 방문 기록에 없음: {t}");
            return ending;
        }

        [Test]
        public void AllFiveEndingsAreReachable()
        {
            var r = Play();
            foreach (var id in new[] { "A", "B", "C", "D", "E" })
                Assert.IsTrue(r.Endings.ContainsKey(id), $"무작위 {Runs}판에서 엔딩 {id}가 한 번도 안 나옴");
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastTranslator.Tests
{
    /// <summary>
    /// 대본과 게임 코드가 서로 맞는지 본다.
    ///   · 대본의 # fx: 는 모두 화면 연출(ScreenFx)이나 소리(AudioCues) 중 하나로 처리된다
    ///   · 대본의 # scene: 은 모두 ScreenFx 장면 표에 있다
    ///   · 리듬 퍼즐은 정답 리듬이 바르게 적혀 있다
    ///   · 세이브(이야기 상태 JSON)를 아무 데서나 저장했다 불러와도 이어지는 대사가 똑같다
    /// 게임 코드는 Assembly-CSharp에 있어 리플렉션으로 부른다. 세이브 폴더는 건드리지 않는다.
    /// </summary>
    public sealed class ContentCoverageTests
    {
        const string InkFolder = "Assets/_Project/Ink";
        const string JsonPath = "Assets/_Project/Ink/main.json";
        const string PuzzleFolder = "Assets/_Project/ScriptableObjects/Puzzles";

        static Type GameType(string fullName)
        {
            var asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Assembly-CSharp");
            Assert.IsNotNull(asm, "Assembly-CSharp가 없음");
            var t = asm.GetType(fullName);
            Assert.IsNotNull(t, fullName + " 타입이 없음");
            return t;
        }

        static IEnumerable<(string file, string value)> Tags(string key)
        {
            var re = new Regex(@"#\s*" + key + @":\s*([A-Za-z0-9_]+)");
            foreach (var path in Directory.GetFiles(InkFolder, "*.ink"))
                foreach (Match m in re.Matches(File.ReadAllText(path)))
                    yield return (Path.GetFileName(path), m.Groups[1].Value);
        }

        [Test]
        public void EveryFxTagIsHandled()
        {
            var handles = GameType("LastTranslator.UI.ScreenFx").GetMethod("Handles", BindingFlags.Public | BindingFlags.Static);
            var forFx = GameType("LastTranslator.Sound.AudioCues").GetMethod("ForFx", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(handles, "ScreenFx.Handles가 없음");
            var missing = Tags("fx")
                .Where(t => !(bool)handles.Invoke(null, new object[] { t.value }) && forFx.Invoke(null, new object[] { t.value }) == null)
                .Select(t => $"{t.file}: {t.value}").Distinct().ToList();
            Assert.IsEmpty(missing, "화면 연출도 소리도 없는 fx:\n" + string.Join("\n", missing));
        }

        [Test]
        public void EverySceneTagIsRegistered()
        {
            var field = GameType("LastTranslator.UI.ScreenFx").GetField("Scenes", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(field, "ScreenFx.Scenes가 없음");
            var ids = new HashSet<string>();
            foreach (var row in (Array)field.GetValue(null))
                ids.Add((string)row.GetType().GetField("Item1").GetValue(row));
            var missing = Tags("scene").Where(t => !ids.Contains(t.value)).Select(t => $"{t.file}: {t.value}").Distinct().ToList();
            Assert.IsEmpty(missing, "장면 표에 없는 scene:\n" + string.Join("\n", missing));
        }

        [Test]
        public void RhythmPuzzlesHaveValidAnswers()
        {
            int rhythm = 0;
            var problems = new List<string>();
            foreach (var path in Directory.GetFiles(PuzzleFolder, "*.asset"))
            {
                var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path.Replace('\\', '/'));
                if (so == null) continue;
                var s = new SerializedObject(so);
                if (s.FindProperty("kind").enumValueIndex != 2) continue; // Rhythm
                rhythm++;
                int here = s.FindProperty("rhythmHere").intValue, near = s.FindProperty("rhythmNear").intValue;
                string id = Path.GetFileNameWithoutExtension(path);
                if (here < 0 && near < 0) problems.Add(id + ": 테두리가 하나도 없음");
                if (here > 3 || near > 3) problems.Add(id + ": 리듬 번호는 0~3");
                if (here == 0 || near == 0) problems.Add(id + ": 정답이 '없음'이면 누르지 않아도 맞음");
                if (string.IsNullOrEmpty(s.FindProperty("rhythmSolved").stringValue)) problems.Add(id + ": 맞췄을 때 문구가 없음");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.GreaterOrEqual(rhythm, 3, "리듬 퍼즐이 3개보다 적음 (p05r, p10r, p14)");
        }

        [Test]
        public void SavedStateContinuesTheSame()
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
            for (int run = 0; run < 40; run++)
            {
                var story = Make();
                int saveAt = rng.Next(5, 120), choice = 0;
                Ink.Runtime.Story copy = null;
                var a = new List<string>();
                var b = new List<string>();
                for (int steps = 0; steps < 400; steps++)
                {
                    while (story.canContinue)
                    {
                        // 게임(StoryRunner.Advance)처럼 줄을 꺼내기 직전 상태를 저장한다
                        if (copy == null && choice >= saveAt)
                        {
                            copy = Make();
                            copy.state.LoadJson(story.state.ToJson());
                        }
                        string line = story.Continue();
                        Feed(story);
                        if (copy != null) a.Add(line);
                    }
                    if (copy != null)
                        while (copy.canContinue)
                        {
                            b.Add(copy.Continue());
                            Feed(copy);
                        }
                    if (story.currentChoices.Count == 0) break;
                    choice++;
                    int pick = rng.Next(story.currentChoices.Count);
                    if (copy != null)
                    {
                        Assert.AreEqual(story.currentChoices.Count, copy.currentChoices.Count, $"{run}번째 판: 불러온 뒤 선택지 수가 달라짐");
                        copy.ChooseChoiceIndex(pick);
                    }
                    story.ChooseChoiceIndex(pick);
                }
                CollectionAssert.AreEqual(a, b, $"{run}번째 판: 불러온 뒤 대사가 달라짐");
            }
        }

        /// <summary>
        /// 대본이 바뀐 세이브는 장면(knot) 첫 줄 직후 상태로 돌린 뒤 장면 처음부터 다시 돈다 (StoryRunner.BeginAtKnot).
        /// 그렇게 다시 돌아도 첫 줄이 같고, 게이지·플래그가 한 번 더 오르지 않아야 한다.
        /// 장면 첫 줄 앞에 "~ x = x + 1" 같은 코드를 두면 여기서 걸린다.
        /// </summary>
        [Test]
        public void KnotRestartKeepsGauges()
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
            Dictionary<string, string> Vars(Ink.Runtime.Story st)
            {
                var d = new Dictionary<string, string>();
                foreach (string name in st.variablesState) d[name] = st.variablesState[name]?.ToString();
                return d;
            }
            var rng = new System.Random(23);
            var seen = new HashSet<string>();
            for (int run = 0; run < 30; run++)
            {
                var story = Make();
                string knot = "";
                for (int steps = 0; steps < 400; steps++)
                {
                    while (story.canContinue)
                    {
                        string line = story.Continue();
                        // StoryRunner.TrackKnot과 같은 규칙
                        if (story.state.callstackDepth == 1)
                        {
                            string path = story.state.currentPathString;
                            if (string.IsNullOrEmpty(path) && story.currentChoices.Count > 0) path = story.currentChoices[0].sourcePath;
                            if (!string.IsNullOrEmpty(path) && char.IsLetter(path[0]))
                            {
                                int dot = path.IndexOf('.');
                                string k = dot < 0 ? path : path.Substring(0, dot);
                                if (k != knot)
                                {
                                    knot = k;
                                    if (seen.Add(k))
                                    {
                                        var copy = Make();
                                        copy.state.LoadJson(story.state.ToJson());
                                        var before = Vars(copy);
                                        copy.ChoosePathString(k);
                                        string again = copy.Continue();
                                        Assert.AreEqual(line.Trim(), again.Trim(), $"장면 {k}: 다시 시작한 첫 줄이 다름");
                                        var after = Vars(copy);
                                        foreach (var kv in before)
                                            Assert.AreEqual(kv.Value, after[kv.Key], $"장면 {k}: 다시 시작하면 {kv.Key}가 바뀜 (첫 줄 앞의 코드를 첫 줄 뒤로)");
                                    }
                                }
                            }
                        }
                        Feed(story);
                    }
                    if (story.currentChoices.Count == 0) break;
                    story.ChooseChoiceIndex(rng.Next(story.currentChoices.Count));
                }
            }
            Assert.Greater(seen.Count, 40, "확인한 장면이 너무 적음");
        }

        /// <summary>퍼즐·입력 태그에 늘 같은 답을 넣는다 (두 이야기가 같은 길로 가게).</summary>
        /// <summary>
        /// 영어 표(en.json)가 대본을 덮는다: 무작위로 여러 판을 돌며 나오는 대사, 선택지, 화자 이름 가운데
        /// 한글이 있는 것은 모두 표에 있어야 한다. 빠졌다면 Tools/Localization/extract.py → en/*.json → build_table.py.
        /// </summary>
        [Test]
        public void EnglishTableCoversScript()
        {
            var table = JsonUtility.FromJson<LocTable>(File.ReadAllText("Assets/_Project/Localization/en.json"));
            var en = new HashSet<string>(table.entries.Select(e => e.ko));
            var hangul = new Regex("[\uAC00-\uD7A3]");
            var missing = new SortedSet<string>();
            void Check(string text)
            {
                if (string.IsNullOrWhiteSpace(text) || !hangul.IsMatch(text)) return;
                if (!en.Contains(text) && !en.Contains(text.Trim())) missing.Add(text.Trim());
            }
            var json = File.ReadAllText(JsonPath);
            var rng = new System.Random(5);
            for (int run = 0; run < 80; run++)
            {
                var story = new Ink.Runtime.Story(json) { allowExternalFunctionFallbacks = true };
                story.BindExternalFunction("in_game", () => true, true);
                story.BindExternalFunction("replay", () => false, true);
                story.BindExternalFunction("seen_ending", (string id) => false, true);
                for (int steps = 0; steps < 400; steps++)
                {
                    while (story.canContinue)
                    {
                        Check(story.Continue());
                        foreach (var tag in story.currentTags)
                            if (tag.StartsWith("speaker:") || tag.StartsWith("title:")) Check(tag.Substring(tag.IndexOf(':') + 1).Trim());
                        Feed(story);
                    }
                    if (story.currentChoices.Count == 0) break;
                    foreach (var c in story.currentChoices) Check(c.text);
                    story.ChooseChoiceIndex(rng.Next(story.currentChoices.Count));
                }
            }
            Assert.IsEmpty(missing, "영어 표에 없는 대본 글:\n" + string.Join("\n", missing.Take(40)));
        }

        [Serializable] class LocTable { public LocEntry[] entries; }
        [Serializable] class LocEntry { public string ko; public string en; }

        static void Feed(Ink.Runtime.Story st)
        {
            foreach (var tag in st.currentTags)
            {
                if (tag.StartsWith("puzzle:"))
                {
                    string id = tag.Substring(7).Trim();
                    st.variablesState["puzzle_result"] = id == "p02" ? "we" : id == "p11" ? "both" : id == "p12" ? "Scatter" : "correct";
                }
                else if (tag.StartsWith("input:")) st.variablesState["input_text"] = "지안";
            }
        }
    }
}

using System;
using System.Collections.Generic;
using LastTranslator.Core;
using UnityEngine;

namespace LastTranslator.Story
{
    /// <summary>
    /// Ink 이야기를 한 줄씩 진행한다. 화면 표시는 하지 않고 이벤트만 낸다.
    ///
    /// Ink 태그 규칙 (줄 끝에 붙임):
    ///   # speaker: 지안        → 화자 이름표
    ///   # puzzle: p07          → 퍼즐을 열고, 끝날 때까지 진행을 멈춤
    ///   # input: jian_name     → 글자 입력창을 열고 멈춤. 입력한 글자는 input_text로 돌아감
    ///   # scene: resonance_room → 배경 전환
    ///   # sfx: lighthouse_3    → 효과음
    ///   # fx: hand_delay_2f    → 연출
    ///   # title: 1장           → 장 제목 카드
    ///   # ending: C            → 이 엔딩을 봤다고 회차 기록(MetaProgress)에 남김
    ///   # learn: Fill All Stay = 모두가 지금 주린다.
    ///                          → 이 줄에서 해원이 읽어 낸 울림을 공명어 도감에 기록 (Lexicon.TryParse).
    ///                            울림 여럿은 / 로 나누고, = 뒤는 도감에 남길 번역 (없으면 이 줄 글자)
    /// </summary>
    public sealed class StoryRunner : MonoBehaviour
    {
        [SerializeField] TextAsset compiledInk; // Ink 패키지가 main.ink를 컴파일한 JSON

        public Ink.Runtime.Story Story { get; private set; }
        public InkVariableBridge Variables { get; private set; }

        public event Action<string, string> LineShown;          // (화자, 대사)
        public event Action<List<Ink.Runtime.Choice>> ChoicesShown;
        public event Action<string> PuzzleRequested;           // 퍼즐 id
        public event Action<int> WordsLearned;                 // # learn: 으로 도감에 새로 채운 칸 수
        public event Action<string> InputRequested;            // 입력 id (jian_name …)
        public event Action<string> SceneRequested;
        public event Action<string> SfxRequested;
        public event Action<string> FxRequested;               // 연출 (hand_delay_2f, nameplate_flicker_once …)
        public event Action<string> TitleRequested;            // 장 제목 카드
        public event Action StoryEnded;

        bool _waiting; // 퍼즐이나 입력이 끝날 때까지 진행을 멈춤

        // ── 세이브용 ─────────────────────────────
        /// <summary>지금 화면에 나온 줄을 꺼내기 직전의 Ink 상태. 세이브는 이것을 저장하고,
        /// 불러오면 이 상태에서 그 줄을 다시 꺼내 같은 화면(대사, 선택지, 퍼즐)으로 돌아온다.</summary>
        public string Checkpoint { get; private set; }
        public string CurrentScene { get; private set; } = "black";
        public string LastSpeaker { get; private set; } = "";
        public string LastLine { get; private set; } = "";
        public int Chapter => Convert.ToInt32(Story.variablesState["chapter"] ?? 1);

        // ── 대본이 바뀐 뒤의 세이브 ─────────────────
        // Ink 상태는 위치를 "장면 이름 + 몇 번째 줄"로 기억해서, 같은 장면 안에 줄이 늘면 옛 세이브가 엉뚱한 줄에서 이어진다.
        // 그래서 세이브에 대본 지문(ScriptHash)과, 지금 장면(knot) 첫 줄을 꺼낸 직후의 상태(KnotCheckpoint)를 함께 남긴다.
        // 불러올 때 대본이 바뀌었으면 그 상태로 돌린 뒤 장면 처음부터 다시 시작한다 (게이지가 두 번 오르지 않는다).
        /// <summary>컴파일된 대본(main.json)의 지문. 대본을 고치면 달라진다.</summary>
        public string ScriptHash { get; private set; } = "";
        /// <summary>지금 진행 중인 장면(knot) 이름.</summary>
        public string Knot { get; private set; } = "";
        /// <summary>이 장면 첫 줄을 꺼낸 직후의 Ink 상태.</summary>
        public string KnotCheckpoint { get; private set; } = "";

        void Awake()
        {
            ScriptHash = Hash(compiledInk.text);
            Story = new Ink.Runtime.Story(compiledInk.text);
            Variables = new InkVariableBridge(Story);
            BindExternalFunctions();
        }

        void BindExternalFunctions()
        {
            // 5장: 강제 판정. Ink에서 {forced_ending() == "C": -> ending_c}
            Story.BindExternalFunction("forced_ending", () =>
            {
                switch (EndingResolver.CheckForced(Variables.State))
                {
                    case ForcedResult.EndingC: return "C";
                    case ForcedResult.EndingB: return "B";
                    case ForcedResult.JianRescue: return "JIAN";
                    default: return "";
                }
            }, lookaheadSafe: true);

            // 5장: 최종 선택지. Ink에서 * {ending_open("A")} [내 말로 전한다]
            Story.BindExternalFunction("ending_open", (string id) =>
                Enum.TryParse(id, out Ending e) && EndingResolver.IsOpen(Variables.State, e),
                lookaheadSafe: true);

            // 다회차 힌트: 엔딩을 하나라도 봤는지, 특정 엔딩을 봤는지 (회차를 넘어 남는 기록)
            Story.BindExternalFunction("replay", () => MetaProgress.IsReplay, lookaheadSafe: true);
            Story.BindExternalFunction("seen_ending", (string id) => MetaProgress.HasSeen(id), lookaheadSafe: true);

            // Inky 테스트용 분기를 건너뛰게 한다 (globals.ink의 in_game()).
            Story.BindExternalFunction("in_game", () => true, lookaheadSafe: true);
        }

        /// <summary>다음 줄로. 대사 창 클릭이나 키 입력에서 호출.</summary>
        public void Advance()
        {
            if (_waiting) return;

            if (Story.canContinue)
            {
                Checkpoint = Story.state.ToJson();
                string text = Story.Continue().Trim();
                TrackKnot();
                string speaker = "";
                string puzzleId = null, inputId = null;
                foreach (var tag in Story.currentTags)
                    HandleTag(tag, ref speaker, ref puzzleId, ref inputId);
                foreach (var tag in Story.currentTags)
                    if (tag.TrimStart().StartsWith("learn:")) Learn(tag.Substring(tag.IndexOf(':') + 1), text);

                if (text.Length > 0)
                {
                    LastSpeaker = speaker;
                    LastLine = text;
                    LineShown?.Invoke(speaker, text);
                }

                // 퍼즐 태그가 붙은 줄에서 멈춘다. 그 아래 { puzzle_result: ... } 분기는
                // CompletePuzzle 이후의 Continue()에서 평가되므로 결과가 제대로 반영된다.
                if (puzzleId != null)
                {
                    _waiting = true;
                    PuzzleRequested?.Invoke(puzzleId);
                }
                else if (inputId != null)
                {
                    _waiting = true;
                    InputRequested?.Invoke(inputId);
                }
                else if (text.Length == 0) Advance(); // 태그만 있는 줄은 건너뜀
                else if (!Story.canContinue && Story.currentChoices.Count > 0)
                {
                    SeeBranch();
                    ChoicesShown?.Invoke(Story.currentChoices); // 선택지 직전 대사와 함께 바로 띄움
                }
                return;
            }

            if (Story.currentChoices.Count > 0)
            {
                SeeBranch();
                ChoicesShown?.Invoke(Story.currentChoices);
                return;
            }

            StoryEnded?.Invoke();
        }

        /// <summary>새 게임: 처음 상태로 되돌리고 첫 줄을 띄운다.</summary>
        public void BeginNew()
        {
            Knot = KnotCheckpoint = "";
            Story.ResetState();
            Variables.Pull();
            _waiting = false;
            CurrentScene = "black";
            SceneRequested?.Invoke(CurrentScene);
            Advance();
        }

        /// <summary>세이브에서: 체크포인트 상태로 돌린 뒤 그 줄부터 다시 꺼낸다.</summary>
        public void BeginFrom(string checkpoint, string scene, string knot = "", string knotCheckpoint = "")
        {
            Knot = knot ?? "";
            KnotCheckpoint = knotCheckpoint ?? "";
            Story.state.LoadJson(checkpoint);
            Variables.Pull();
            _waiting = false;
            CurrentScene = string.IsNullOrEmpty(scene) ? "black" : scene;
            SceneRequested?.Invoke(CurrentScene);
            Advance();
        }

        /// <summary>
        /// 대본이 바뀐 세이브: 장면 첫 줄 직후의 상태(게이지)로 돌린 뒤 그 장면 처음부터 다시 시작한다.
        /// 그 상태를 못 읽으면 세이브 시점 상태에서 장면 처음으로 간다.
        /// </summary>
        public void BeginAtKnot(string knotCheckpoint, string knot, string fallbackState, string scene)
        {
            try { Story.state.LoadJson(knotCheckpoint); }
            catch (Exception e)
            {
                Debug.LogWarning("[StoryRunner] 장면 직전 상태를 읽지 못해 저장 시점 상태를 씁니다: " + e.Message);
                Story.state.LoadJson(fallbackState);
            }
            Story.ChoosePathString(knot);
            Knot = knot;
            KnotCheckpoint = Story.state.ToJson();
            Variables.Pull();
            _waiting = false;
            CurrentScene = string.IsNullOrEmpty(scene) ? "black" : scene;
            SceneRequested?.Invoke(CurrentScene);
            Advance();
        }

        /// <summary>
        /// 줄을 꺼낸 뒤 장면(knot)이 바뀌었으면, 장면 첫 줄을 꺼낸 바로 뒤 상태를 장면 체크포인트로 삼는다.
        /// 앞 장면 끝과 선택지 안의 게이지 변화가 모두 들어 있고, 다시 시작하면 첫 줄 앞의 Ink 코드만 한 번 더 돈다.
        /// 그래서 장면 첫 줄 앞에는 덧셈 같은 코드를 두지 않는다 (테스트 KnotRestartKeepsGauges).
        /// </summary>
        void TrackKnot()
        {
            if (Story.state.callstackDepth != 1) return; // 터널·함수 안에서는 바깥 장면을 그대로 둔다
            string path = Story.state.currentPathString;
            if (string.IsNullOrEmpty(path) && Story.currentChoices.Count > 0) path = Story.currentChoices[0].sourcePath; // 첫 줄 바로 뒤가 선택지
            if (string.IsNullOrEmpty(path) || !char.IsLetter(path[0])) return;
            int dot = path.IndexOf('.');
            string knot = dot < 0 ? path : path.Substring(0, dot);
            if (knot == Knot) return;
            Knot = knot;
            KnotCheckpoint = Story.state.ToJson();
            // 장 첫머리: 장 선택이 여기부터 새 회차를 시작할 수 있게 남긴다 (~ chapter = N 은 첫 줄 앞에서 이미 돌았다)
            if (knot == $"ch{Chapter}_start")
                MetaProgress.RecordChapterStart(Chapter, knot, KnotCheckpoint, ScriptHash, Variables.State);
        }

        // ── 갈림길 기록 (장 선택 화면의 흐름도) ─────────────────

        List<string> _knotOrder;

        /// <summary>대본 안 장면(knot)의 차례. 흐름도에서 갈림길을 대본 순서대로 늘어놓을 때 쓴다.</summary>
        int KnotIndex(string knot)
        {
            if (_knotOrder == null)
            {
                _knotOrder = new List<string>();
                foreach (var name in Story.mainContentContainer.namedContent.Keys) _knotOrder.Add(name);
            }
            int i = _knotOrder.IndexOf(knot);
            return i < 0 ? 999 : i;
        }

        /// <summary>지금 선택지 묶음을 갈림길로 남긴다. 테스트용(Inky 전용) 선택지는 게임에 나오지 않으니 남지 않는다.</summary>
        void SeeBranch()
        {
            var list = Story.currentChoices;
            if (list.Count < 2) return;
            string src = list[0].sourcePath ?? "";
            int cut = src.LastIndexOf('.');
            string id = cut > 0 ? src.Substring(0, cut) : src;
            int dot = id.IndexOf('.');
            string knot = dot < 0 ? id : id.Substring(0, dot);
            var options = new List<(string, string)>();
            foreach (var c in list) options.Add((c.targetPath?.componentsString ?? "", (c.text ?? "").Trim()));
            MetaProgress.SeeBranch(id, Chapter, KnotIndex(knot), LastLine, options);
        }

        /// <summary>이 회차에서 그 선택지를 골랐는가 (Ink 방문 기록).</summary>
        bool Visited(string path) => !string.IsNullOrEmpty(path) && Story.state.VisitCountAtPathString(path) > 0;

        static string Hash(string s)
        {
            ulong h = 14695981039346656037UL;
            foreach (char c in s)
            {
                h ^= c;
                h *= 1099511628211UL;
            }
            return h.ToString("x16");
        }

        public void Choose(int index)
        {
            var list = Story.currentChoices;
            if (index >= 0 && index < list.Count && list.Count >= 2)
                MetaProgress.TakeBranch(list[index].targetPath?.componentsString ?? "");
            Story.ChooseChoiceIndex(index);
            Advance();
        }

        /// <summary>퍼즐이 끝나면 호출. 결과는 Ink 변수 puzzle_result로 넘긴다.</summary>
        public void CompletePuzzle(string result)
        {
            Variables.Set("puzzle_result", result);
            _waiting = false;
            Advance();
        }

        /// <summary>입력창이 닫히면 호출. 글자는 Ink 변수 input_text로 넘긴다.</summary>
        public void CompleteInput(string text)
        {
            string t = (text ?? "").Trim();
            // 영어로 할 때 지안의 이름을 로마자로 써도 같은 이름으로 받는다 (Ink는 한국어 이름으로 비교한다)
            string low = t.ToLowerInvariant().Replace("-", "").Replace(" ", "");
            if (low == "jian" || low == "ohjian" || low == "jianoh") t = low == "jian" ? "지안" : "오지안";
            Variables.Set("input_text", t);
            _waiting = false;
            Advance();
        }

        void Learn(string spec, string line)
        {
            if (!Glyphs.Lexicon.TryParse(spec, out var utterances, out var example))
            {
                Debug.LogWarning("[StoryRunner] learn 태그를 읽지 못했습니다: " + spec);
                return;
            }
            if (string.IsNullOrEmpty(example)) example = line.Trim('(', ')', ' ', '"');
            int added = 0;
            foreach (var u in utterances) added += Glyphs.Lexicon.Learn(u, Chapter, example);
            if (added > 0) WordsLearned?.Invoke(added);
        }

        void HandleTag(string tag, ref string speaker, ref string puzzleId, ref string inputId)
        {
            int colon = tag.IndexOf(':');
            if (colon < 0) return;
            string key = tag.Substring(0, colon).Trim();
            string value = tag.Substring(colon + 1).Trim();

            switch (key)
            {
                case "speaker": speaker = value; break;
                case "scene": CurrentScene = value; SceneRequested?.Invoke(value); break;
                case "sfx": SfxRequested?.Invoke(value); break;
                case "fx": FxRequested?.Invoke(value); break;
                case "title": TitleRequested?.Invoke(value); break;
                case "puzzle": puzzleId = value; break;
                case "input": inputId = value; break;
                case "ending":
                    MetaProgress.RecordEnding(value);
                    MetaProgress.RecordRun(value, Variables.State);
                    MetaProgress.CreditEnding(value, Visited);
                    break;
                case "meet": People.Meet(value); break;
            }
        }
    }
}

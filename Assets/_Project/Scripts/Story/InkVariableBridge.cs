using System;
using Ink.Runtime;
using LastTranslator.Core;

namespace LastTranslator.Story
{
    /// <summary>
    /// Ink 변수 ↔ GameState 연결. 게이지와 플래그의 원본은 Ink(globals.ink)이고,
    /// C#은 바뀔 때마다 스냅숏을 갱신해 UI와 엔딩 판정에 쓴다.
    /// </summary>
    public sealed class InkVariableBridge
    {
        public GameState State { get; } = new GameState();
        public event Action<GameState> Changed;

        readonly Ink.Runtime.Story _story;

        static readonly string[] Watched =
        {
            "resonance", "trust", "anchor",
            "distortion_count", "refusal_count", "father_bond", "jungwoo_visits",
            "heard_three_meaning", "lonely_word", "jian_named",
        };

        public InkVariableBridge(Ink.Runtime.Story story)
        {
            _story = story;
            foreach (var name in Watched)
                story.ObserveVariable(name, (_, __) => Pull());
            Pull();
        }

        /// <summary>Ink → C#. 세이브를 불러온 뒤에도 호출한다.</summary>
        public void Pull()
        {
            State.Resonance = GetInt("resonance");
            State.Trust = GetInt("trust");
            State.Anchor = GetInt("anchor");
            State.DistortionCount = GetInt("distortion_count");
            State.RefusalCount = GetInt("refusal_count");
            State.FatherBond = GetInt("father_bond");
            State.JungwooVisits = GetInt("jungwoo_visits");
            State.HeardThreeMeaning = GetBool("heard_three_meaning");
            State.LonelyWord = GetBool("lonely_word");
            State.JianNamed = GetBool("jian_named");
            Changed?.Invoke(State);
        }

        /// <summary>C# → Ink. 퍼즐 결과처럼 게임 쪽에서 정해지는 값만 쓴다.</summary>
        public void Set(string name, object value) => _story.variablesState[name] = value;

        int GetInt(string name) => Convert.ToInt32(_story.variablesState[name] ?? 0);
        bool GetBool(string name)
        {
            var v = _story.variablesState[name];
            return v is bool b ? b : Convert.ToInt32(v ?? 0) != 0;
        }
    }
}

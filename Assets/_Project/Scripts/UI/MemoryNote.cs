using System.Collections.Generic;
using LastTranslator.Localization;
using LastTranslator.Core;
using LastTranslator.Story;
using TMPro;
using UnityEngine;

namespace LastTranslator.UI
{
    /// <summary>
    /// 게이지 아래 오른쪽에 잠깐 뜨는 한 줄. 엔딩을 가르는 숨은 판정이 바뀌었을 때만 알린다
    /// (아버지와의 유대, 왜곡, 거부, 지안의 이름, 세 번 깜빡임의 뜻, 외로움의 말).
    /// 숫자로 드러나는 게이지(공명도·신뢰)는 HudView가 깜빡여 알리고, 닻은 끝까지 숨긴다.
    /// 피그마 "05 인물 초상 · 대화 배치 초안"의 MemoryNote.
    /// </summary>
    public sealed class MemoryNote : MonoBehaviour
    {
        [SerializeField] StoryRunner runner;
        [SerializeField] TMP_Text label;
        [SerializeField] CanvasGroup group;

        const float Hold = 3.5f, Fade = 0.35f;

        readonly Queue<string> _queue = new Queue<string>();
        GameState _last;
        float _shownAt = -99f;
        bool _showing;

        void Start()
        {
            if (group != null) group.alpha = 0f;
            runner.Variables.Changed += OnChanged;
            _last = Copy(runner.Variables.State);
        }

        void OnDestroy()
        {
            if (runner != null && runner.Variables != null) runner.Variables.Changed -= OnChanged;
        }

        void OnChanged(GameState s)
        {
            var prev = _last;
            _last = Copy(s);
            if (prev == null || HudView.IsQuiet) { _queue.Clear(); return; }
            if (s.FatherBond > prev.FatherBond) _queue.Enqueue("아버지와 조금 가까워졌다");
            if (s.DistortionCount > prev.DistortionCount) _queue.Enqueue(Loc.F("번역을 바꿔 전했다 · 아무도 모른다  {0}/3", s.DistortionCount));
            if (s.RefusalCount > prev.RefusalCount) _queue.Enqueue(Loc.F("번역을 거부했다 · 위원회가 기억한다  {0}/3", s.RefusalCount));
            if (s.JianNamed && !prev.JianNamed) _queue.Enqueue("지안의 이름이 해원에게 남았다");
            if (s.HeardThreeMeaning && !prev.HeardThreeMeaning) _queue.Enqueue("세 번 깜빡임의 뜻을 알았다");
            if (s.LonelyWord && !prev.LonelyWord) _queue.Enqueue("에코가 그 울림을 간직했다");
        }

        void Update()
        {
            float now = Time.unscaledTime;
            if (!_showing && _queue.Count > 0)
            {
                label.text = "<color=#3FD1C4>—</color>  " + _queue.Dequeue();
                _shownAt = now;
                _showing = true;
            }
            if (!_showing) return;
            float t = now - _shownAt;
            float a = t < Fade ? t / Fade : t > Hold - Fade ? Mathf.Clamp01((Hold - t) / Fade) : 1f;
            if (group != null) group.alpha = a;
            if (t >= Hold)
            {
                _showing = false;
                if (group != null) group.alpha = 0f;
            }
        }

        static GameState Copy(GameState s) => s == null ? null : new GameState
        {
            FatherBond = s.FatherBond,
            DistortionCount = s.DistortionCount,
            RefusalCount = s.RefusalCount,
            JianNamed = s.JianNamed,
            HeardThreeMeaning = s.HeardThreeMeaning,
            LonelyWord = s.LonelyWord,
        };
    }
}

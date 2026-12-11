using System.Collections.Generic;
using LastTranslator.Save;
using TMPro;
using UnityEngine;

namespace LastTranslator.Localization
{
    /// <summary>
    /// 화면의 TMP 글자를 지켜보다가, 글이 바뀌면 영어 표(Loc.Rich)로 바꿔 넣는다.
    /// 장면에 처음부터 있는 글(버튼, 제목)과 코드가 넣는 고정 문구를 한 곳에서 처리한다.
    /// 한국어로 돌아가면 바꿔 넣었던 글을 원래 글로 되돌린다.
    /// 표도 여기서 읽는다 (en.json). 다른 스크립트보다 먼저 깨어난다.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class LocalizedTexts : MonoBehaviour
    {
        [SerializeField] TextAsset english;

        sealed class Seen { public string shown, original; }

        readonly Dictionary<TMP_Text, Seen> _seen = new Dictionary<TMP_Text, Seen>();
        readonly List<TMP_Text> _texts = new List<TMP_Text>();
        float _rescan;
        bool _english;

        void Awake()
        {
            Loc.Load(english != null ? english.text : "");
            _english = Loc.English;
            GameSettings.Changed += OnSettings;
        }

        void OnDestroy() => GameSettings.Changed -= OnSettings;

        void OnSettings()
        {
            bool now = Loc.English;
            if (now == _english) return;
            _english = now;
            Rescan();
            foreach (var kv in _seen)
            {
                if (kv.Key == null) continue;
                if (!now && kv.Value.original != null && kv.Key.text == kv.Value.shown) kv.Key.text = kv.Value.original;
                kv.Value.shown = null; // 다음 LateUpdate에서 다시 본다
            }
            Loc.NotifyChanged();
        }

        void Rescan()
        {
            _texts.Clear();
            GetComponentsInChildren(true, _texts);
        }

        void LateUpdate()
        {
            if (Time.unscaledTime >= _rescan)
            {
                _rescan = Time.unscaledTime + 0.5f;
                Rescan();
            }
            for (int i = 0; i < _texts.Count; i++)
            {
                var t = _texts[i];
                if (t == null || !t.isActiveAndEnabled) continue;
                string cur = t.text;
                if (!_seen.TryGetValue(t, out var s)) _seen[t] = s = new Seen();
                if (ReferenceEquals(cur, s.shown)) continue;
                if (!_english) { s.shown = cur; s.original = null; continue; }
                string tr = Loc.Rich(cur);
                if (!ReferenceEquals(tr, cur))
                {
                    s.original = cur;
                    t.text = tr;
                    s.shown = t.text;
                }
                else
                {
                    s.shown = cur;
                    if (s.original != null && cur != s.original) s.original = null;
                }
            }
        }
    }
}

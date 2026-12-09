using LastTranslator.Core;
using LastTranslator.Story;
using TMPro;
using UnityEngine;

namespace LastTranslator.UI
{
    /// <summary>
    /// 오른쪽 위 게이지. 공명도와 신뢰만 보이고 자아는 숨긴다.
    /// 값이 바뀌면 그 줄이 잠깐 빛나며 커졌다 돌아온다 (오르면 금색, 내리면 붉은색).
    /// 숨은 닻은 숫자도 깜빡임도 없다.
    /// showDebug를 켜면 닻과 자아, 구간도 보인다 (개발용: 에디터와 Development Build에서만).
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] StoryRunner runner;
        [SerializeField] TMP_Text gaugeText;
        [SerializeField] bool showDebug = true;

        const float FlashSeconds = 1.1f;
        static readonly Color Up = new Color(0.910f, 0.757f, 0.353f);   // 금색 #E8C15A
        static readonly Color Down = new Color(0.878f, 0.337f, 0.294f); // 붉은색 #E0564B
        static readonly Color Teal = new Color(0.247f, 0.820f, 0.769f); // #3FD1C4
        static readonly Color Paper = new Color(0.949f, 0.937f, 0.910f);

        static float _quietUntil;

        GameState _state;
        int _lastRes, _lastTrust;
        bool _hasLast;
        float _resAt = -99f, _trustAt = -99f;
        bool _resUp, _trustUp;
        Vector3 _baseScale = Vector3.one;

        /// <summary>새로 시작하거나 불러올 때: 값이 한꺼번에 바뀌어도 깜빡이지 않는다.</summary>
        public static void Quiet() => _quietUntil = Time.unscaledTime + 0.3f;

        void Start()
        {
            _baseScale = gaugeText.transform.localScale;
            runner.Variables.Changed += Refresh;
            Refresh(runner.Variables.State);
        }

        void OnDestroy()
        {
            if (runner != null && runner.Variables != null) runner.Variables.Changed -= Refresh;
        }

        void Refresh(GameState s)
        {
            _state = s;
            bool quiet = !_hasLast || Time.unscaledTime < _quietUntil;
            if (!quiet && s.Resonance != _lastRes)
            {
                _resAt = Time.unscaledTime;
                _resUp = s.Resonance > _lastRes;
            }
            if (!quiet && s.Trust != _lastTrust)
            {
                _trustAt = Time.unscaledTime;
                _trustUp = s.Trust > _lastTrust;
            }
            _lastRes = s.Resonance;
            _lastTrust = s.Trust;
            _hasLast = true;
            Draw();
        }

        void Update()
        {
            if (_state == null) return;
            float now = Time.unscaledTime;
            if (now - _resAt < FlashSeconds + 0.1f || now - _trustAt < FlashSeconds + 0.1f) Draw();
        }

        /// <summary>0이면 끝, 1이면 막 바뀐 참. 두 번 깜빡이며 잦아든다.</summary>
        static float Flash(float since)
        {
            if (since < 0f || since >= FlashSeconds) return 0f;
            float t = since / FlashSeconds;
            float blink = 0.5f + 0.5f * Mathf.Cos(t * Mathf.PI * 4f); // 1 → 0 → 1 → 0 → 1
            return blink * (1f - t);
        }

        void Draw()
        {
            var s = _state;
            float now = Time.unscaledTime;
            float res = Flash(now - _resAt), trust = Flash(now - _trustAt);

            string resColor = Hex(Color.Lerp(Teal, _resUp ? Up : Down, res));
            string trustColor = Hex(Color.Lerp(Paper, _trustUp ? Up : Down, trust));
            string resSize = res > 0f ? $"<size={100 + 18 * res:0}%>" : "";
            string trustSize = trust > 0f ? $"<size={100 + 18 * trust:0}%>" : "";
            string text = $"공명도  {resSize}<color=#{resColor}>{s.Resonance}</color>{(res > 0f ? "</size>" : "")}\n" +
                          $"<color=#{trustColor}>신뢰  {trustSize}{s.Trust}{(trust > 0f ? "</size>" : "")}</color>";
            if (showDebug && Debug.isDebugBuild)
                text += $"\n<size=70%><color=#8A949E>닻 {s.Anchor} · 자아 {s.Ego} ({s.EgoBand})</color></size>";
            gaugeText.text = text;
            gaugeText.transform.localScale = _baseScale * (1f + 0.04f * Mathf.Max(res, trust));
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}

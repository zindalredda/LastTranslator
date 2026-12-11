using System.Collections.Generic;
using LastTranslator.Core;
using LastTranslator.Glyphs;
using LastTranslator.Save;
using LastTranslator.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 자아 구간 화면 연출 (그래픽 초안 4번). "공명도가 오를수록 코러스의 빛이 인간 쪽 화면으로 스며든다."
    ///  · 안정(13↑): 아무것도 없다.
    ///  · 흔들림(6~12): 가장자리에 옅은 청록 빛, 문양 몇 개가 떠올랐다 사라진다. 자아가 낮을수록 짙어진다.
    ///  · 위험(5↓): 빛과 문양 조각이 가장자리를 덮고 천천히 숨 쉬듯 맥동한다. 떠다니는 문양이 늘고 안쪽으로 번진다.
    /// 구간이 나빠지는 순간에는 한 번 확 번진다.
    /// 이름표("해원"→"여기")는 GameController.ResolveSpeaker가 맡는다. 일기, 선택지 말투, 지안 대사는 Ink에서 ego()로 분기한다.
    ///
    /// 개발용: 에디터와 Development Build에서 F9를 누르면 화면 연출만 자아 12 → 8 → 5 → 2 → 원래 값으로 바꿔 볼 수 있다.
    /// (Ink 변수는 건드리지 않는다. 1~3장에서는 자아가 8 아래로 잘 내려가지 않아서 위험 구간 확인용으로 둔다.)
    /// </summary>
    public sealed class EgoBandPresenter : MonoBehaviour
    {
        [SerializeField] StoryRunner runner;
        [SerializeField] Image edgeGlow;        // Art/Fx/ego_edge_glow
        [SerializeField] Image edgeMarks;       // Art/Fx/ego_edge_marks
        [SerializeField] RectTransform driftRoot;
        [SerializeField] GlyphLibrary library;
        [SerializeField] Color tint = Palette.ResonanceTeal;
        [SerializeField] int maxDrifting = 12;
        [SerializeField] float creepPerSecond = 0.35f; // 연출 세기가 목표값을 따라가는 속도

        // ── 개발용 강제 자아 ─────────────────────────────
        static readonly int[] DebugSteps = { 12, 8, 5, 2 };
        static int _debugStep = -1;
        /// <summary>F9로 정한 화면용 자아 값. null이면 실제 값.</summary>
        public static int? DebugEgo => _debugStep < 0 ? (int?)null : DebugSteps[_debugStep];

        /// <summary>화면 연출에 쓰는 자아 구간 (개발용 강제 값 반영).</summary>
        /// <summary>지금 화면에 보이는 세기 0~1과 위험 구간 깊이 0~1. 소리(AudioDirector)가 따라 쓴다.</summary>
        public static float Intensity { get; private set; }
        public static float Depth { get; private set; }

        public static EgoBand EffectiveBand(GameState s) => Bands.Ego(DebugEgo ?? s.Ego);

        // ── 상태 ─────────────────────────────
        float _target;      // 0(안정) ~ 1(위험 경계)
        float _depth;       // 위험 구간 안에서 더 깊은 정도 0~1 (자아 5 → 0)
        float _intensity;   // 화면에 보이는 값, _target을 천천히 따라간다
        float _surge;       // 구간이 나빠질 때 한 번 번지는 값
        EgoBand _band = EgoBand.Stable;
        bool _started;

        sealed class Drifter
        {
            public Image image;
            public float born, life, size, spin;
            public Vector2 from, to;
        }

        readonly List<Drifter> _drifters = new List<Drifter>();

        void Start()
        {
            runner.Variables.Changed += OnChanged;
            Apply(runner.Variables.State, instant: true);
            _started = true;
        }

        void OnDestroy()
        {
            if (runner != null && runner.Variables != null) runner.Variables.Changed -= OnChanged;
        }

        void OnChanged(GameState s) => Apply(s, instant: false);

        void Apply(GameState s, bool instant)
        {
            int ego = DebugEgo ?? s.Ego;
            var band = Bands.Ego(ego);
            _target = Mathf.Clamp01((13 - ego) / 8f);
            _depth = Mathf.Clamp01((5 - ego) / 5f);
            if (_started && band < _band) _surge = 1f; // Danger < Shaky < Stable
            _band = band;
            if (instant) _intensity = _target;
        }

        void Update()
        {
            DebugKeys();

            float dt = Time.deltaTime;
            _intensity = Mathf.MoveTowards(_intensity, _target, creepPerSecond * dt);
            Intensity = _intensity;
            Depth = _band == EgoBand.Danger ? _depth : 0f;
            _surge = Mathf.MoveTowards(_surge, 0f, dt / 1.6f);

            float t = Time.time;
            bool danger = _band == EgoBand.Danger;
            // 맥동: 위험 구간에서만 뚜렷하게, 깊을수록 빠르고 크다
            float pulseAmp = danger ? 0.18f + 0.17f * _depth : 0.06f;
            if (GameSettings.ReduceMotion) pulseAmp *= 0.25f;
            float pulseSpeed = danger ? 1.4f + 1.2f * _depth : 0.7f;
            float pulse = 1f + pulseAmp * Mathf.Sin(t * pulseSpeed);

            float glowA = Mathf.Clamp01(_intensity * 0.7f * pulse + _surge * 0.45f);
            // 문양 조각은 흔들림 중반부터 보이기 시작한다
            float marksBase = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 1f, _intensity));
            float marksA = Mathf.Clamp01(marksBase * (danger ? 0.95f : 0.55f) * (1f + pulseAmp * Mathf.Sin(t * pulseSpeed + 1.3f)) + _surge * 0.5f);

            SetAlpha(edgeGlow, glowA);
            SetAlpha(edgeMarks, marksA);
            if (edgeMarks != null)
            {
                // 위험 구간에서는 조각이 안쪽으로 조금씩 밀려 들어온다
                float s = GameSettings.ReduceMotion ? 1f : 1f - (danger ? 0.025f + 0.035f * _depth : 0f) * (0.5f + 0.5f * Mathf.Sin(t * 0.5f));
                edgeMarks.rectTransform.localScale = new Vector3(s, s, 1f);
            }

            UpdateDrifters(t, danger);
        }

        void SetAlpha(Image img, float a)
        {
            if (img == null) return;
            img.color = new Color(tint.r, tint.g, tint.b, a);
            img.enabled = a > 0.003f;
        }

        // ── 떠다니는 문양 ─────────────────────────────

        void UpdateDrifters(float t, bool danger)
        {
            if (driftRoot == null || library == null) return;
            int wanted = Mathf.RoundToInt(Mathf.Clamp01(_intensity + _surge * 0.3f) * maxDrifting);
            if (_intensity < 0.05f) wanted = 0;

            int alive = 0;
            foreach (var d in _drifters)
            {
                if (!d.image.gameObject.activeSelf) continue;
                float k = (t - d.born) / d.life;
                if (k >= 1f)
                {
                    d.image.gameObject.SetActive(false);
                    continue;
                }
                alive++;
                d.image.rectTransform.anchoredPosition = Vector2.Lerp(d.from, d.to, k);
                d.image.rectTransform.localEulerAngles = new Vector3(0, 0, d.spin * k);
                // 천천히 떠올라 머물다 사라진다
                float fade = Mathf.Sin(k * Mathf.PI);
                float a = fade * (danger ? 0.55f : 0.32f);
                d.image.color = new Color(tint.r, tint.g, tint.b, a);
            }

            // 한 프레임에 하나씩만 띄워서 몰려나오지 않게
            if (alive < wanted) Spawn(t, danger);
        }

        void Spawn(float t, bool danger)
        {
            var sprite = PickCore();
            if (sprite == null) return;

            Drifter d = null;
            foreach (var x in _drifters)
                if (!x.image.gameObject.activeSelf) { d = x; break; }
            if (d == null)
            {
                var go = new GameObject("Drift", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(driftRoot, false);
                d = new Drifter { image = go.GetComponent<Image>() };
                d.image.raycastTarget = false;
                d.image.preserveAspect = true;
                _drifters.Add(d);
            }

            var area = driftRoot.rect;
            float margin = danger ? 230f : 150f;
            Vector2 p = EdgePoint(area, margin);
            // 가장자리에서 안쪽으로 번진다 (위험할수록 멀리)
            Vector2 inward = (-p).normalized * Random.Range(20f, danger ? 140f : 60f);
            if (inward.y < 0f) inward.y *= 0.3f; // 아래(대사 창 쪽)로는 거의 흘러내리지 않는다

            d.image.sprite = sprite;
            d.size = Random.Range(70f, danger ? 170f : 120f);
            d.image.rectTransform.sizeDelta = new Vector2(d.size, d.size);
            d.from = p;
            d.to = p + inward;
            d.spin = Random.Range(-25f, 25f);
            d.born = t;
            d.life = Random.Range(4f, 7.5f);
            d.image.color = new Color(tint.r, tint.g, tint.b, 0f);
            d.image.gameObject.SetActive(true);
        }

        Sprite PickCore()
        {
            var cores = library.cores;
            if (cores == null || cores.Length == 0) return null;
            for (int i = 0; i < 6; i++)
            {
                var s = cores[Random.Range(0, cores.Length)];
                if (s != null) return s;
            }
            return null;
        }

        /// <summary>대사 창이 차지하는 화면 아래쪽 비율. 문양 조각이 글 사이에 끼지 않게 이 높이 아래로는 내려오지 않는다.</summary>
        const float DialogueBandRatio = 0.36f;

        /// <summary>driftRoot 중심 기준 좌표로, 위·왼쪽·오른쪽 가장자리 띠 안 임의의 점 (대사 창 높이 위쪽만).</summary>
        static Vector2 EdgePoint(Rect area, float margin)
        {
            float hw = area.width * 0.5f, hh = area.height * 0.5f;
            float floor = -hh + area.height * DialogueBandRatio + margin * 0.5f;
            float inset = Random.Range(10f, margin);
            switch (Random.Range(0, 3))
            {
                case 0: return new Vector2(Random.Range(-hw, hw), hh - inset);          // 위
                case 1: return new Vector2(-hw + inset, Random.Range(floor, hh));       // 왼쪽
                default: return new Vector2(hw - inset, Random.Range(floor, hh));       // 오른쪽
            }
        }

        // ── 개발용 ─────────────────────────────

        void DebugKeys()
        {
            if (!Debug.isDebugBuild) return;
            var kb = Keyboard.current;
            if (kb == null || !kb.f9Key.wasPressedThisFrame) return;
            _debugStep = _debugStep + 1 >= DebugSteps.Length ? -1 : _debugStep + 1;
            Debug.Log(DebugEgo.HasValue
                ? $"[자아 연출] 화면용 자아 {DebugEgo} ({Bands.Ego(DebugEgo.Value)}). Ink 값은 그대로."
                : "[자아 연출] 실제 자아 값으로 돌아감.");
            Apply(runner.Variables.State, instant: false);
        }

        void OnGUI()
        {
            if (!DebugEgo.HasValue) return;
            GUI.Label(new Rect(12, 8, 420, 24), $"F9 자아 미리보기: {DebugEgo} ({Bands.Ego(DebugEgo.Value)})");
        }
    }
}

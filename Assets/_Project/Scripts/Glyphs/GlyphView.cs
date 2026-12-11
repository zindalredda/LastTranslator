using System.Linq;
using LastTranslator.Core.Glyphs;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.Glyphs
{
    /// <summary>
    /// 울림 하나를 다섯 층의 Image로 그린다. Build Game Scene이 퍼즐 패널 안에 만든다.
    /// 자식 구조: Ring1~4(세기) / Rim(자리) / RimSecond / Flow(흐름) / Tremble{CoreA, CoreB}(핵, 결의 떨림).
    /// 겹침: 핵 둘은 한가운데에 그대로 포개어 그린다 (순서는 enum 순으로 고정).
    /// 겹침 보여 주기: RevealOverlap()을 부르면 두 핵이 잠깐 양옆으로 벌어졌다가 다시 포개진다
    ///       (퍼즐에서 겹친 문양이 처음 나올 때). 끝난 모양은 늘 포갠 모양.
    /// 부정: 핵에 [고요]가 겹치면 [고요]의 그릇을 투명도 0.5 받침으로 그린다
    ///       (감각 계열 핵은 이미 그릇이 있으므로 그릇을 한 겹 더 크게). 바이블 「조합 표기」.
    /// </summary>
    public sealed class GlyphView : MonoBehaviour
    {
        [SerializeField] GlyphLibrary library;
        [SerializeField] Image coreA;
        [SerializeField] Image coreB;      // 겹침용 두 번째 핵
        [SerializeField] Image rim;
        [SerializeField] Image rimSecond;  // [어울림]의 두 번째 자리
        [SerializeField] Image flow;
        [SerializeField] Image[] rings = new Image[4];
        [SerializeField] RectTransform trembleTarget;

        Tone _tone;
        Vector2 _basePos;
        float _alphaA = 1f, _alphaB = 1f;
        Color _toneColor;
        Image _halo;
        Image _mark; // 결 모양 (ToneShapes)
        bool _coresCached;
        Vector2 _aPos, _bPos;

        const float HaloRatio = 0.9f; // 후광 지름 (문양 폭 대비)

        // 겹침 보여 주기
        const float SplitOut = 0.45f, SplitHold = 0.9f, SplitIn = 0.6f;
        const float SplitDistance = 0.2f; // 문양 폭 대비, 핵마다 한쪽으로
        const float SplitScale = 0.72f;
        float _splitStart = -1f;
        bool _canSplit;

        const float MarkAnchor = 0.8f; // 결 모양 자리 (문양 상자 기준, 0.5가 가운데)

        void Awake() => _basePos = trembleTarget.anchoredPosition;

        public void Show(Utterance u)
        {
            // 겹침에는 순서가 없으므로 핵을 늘 같은 순서(enum 순)로 놓는다.
            // 고른 순서와 상관없이 같은 조합은 퍼즐 문양과 똑같은 자리에 그려진다.
            var cores = u.Cores.OrderBy(c => c).ToList();
            Set(coreA, cores.Count > 0 ? library.CoreSprite(cores[0]) : null);
            Set(coreB, cores.Count > 1 ? library.CoreSprite(cores[1]) : null);
            Set(rim, u.Places.Count > 0 ? library.Rim(u.Places[0]) : null);
            Set(rimSecond, u.Places.Count > 1 ? library.Rim(u.Places[1]) : null);
            Set(flow, library.FlowArrow(u.Flow));
            for (int i = 0; i < rings.Length; i++)
                Set(rings[i], i < u.Intensity ? library.Ring(i) : null);

            _tone = u.Tone;
            var color = Palette.Of(u.Tone);
            _toneColor = color;
            EnsureHalo();
            coreA.color = coreB.color = color;
            if (!_coresCached)
            {
                _aPos = coreA.rectTransform.anchoredPosition;
                _bPos = coreB.rectTransform.anchoredPosition;
                _coresCached = true;
            }
            coreA.rectTransform.localScale = coreB.rectTransform.localScale = Vector3.one;
            coreA.rectTransform.anchoredPosition = _aPos;
            coreB.rectTransform.anchoredPosition = _bPos;
            rim.color = rimSecond.color = flow.color = Palette.ResonanceTeal;
            foreach (var r in rings) r.color = new Color(Palette.ResonanceTeal.r, Palette.ResonanceTeal.g, Palette.ResonanceTeal.b, 0.8f);

            // 그리는 순서 되돌리기 (앞서 부정 받침으로 순서가 바뀌었을 수 있음)
            coreB.transform.SetAsLastSibling();

            _alphaA = _alphaB = 1f;
            _splitStart = -1f;
            _canSplit = cores.Count == 2 && cores[0] != cores[1] && !cores.Contains(CoreGlyph.Silence);

            // 부정 받침
            if (cores.Count == 2 && cores.Contains(CoreGlyph.Silence) && cores[0] != cores[1])
            {
                bool silenceFirst = cores[0] == CoreGlyph.Silence;
                var under = silenceFirst ? coreA : coreB;
                var other = silenceFirst ? cores[1] : cores[0];
                under.color = new Color(color.r, color.g, color.b, 0.5f);
                if (IsSense(other)) under.rectTransform.localScale = Vector3.one * 1.3f;
                under.transform.SetAsFirstSibling();
                if (silenceFirst) _alphaA = 0.5f; else _alphaB = 0.5f;
            }
            _halo.transform.SetAsFirstSibling(); // 후광은 늘 맨 뒤
        }

        /// <summary>
        /// 겹친 두 핵을 잠깐 벌려 무엇과 무엇이 겹쳤는지 보여 준다. 핵이 하나이거나 부정 받침이면 아무것도 안 한다.
        /// 지금 보이는 울림(Show 직후)에만 적용된다.
        /// </summary>
        public bool RevealOverlap(float delay = 0.4f)
        {
            if (!_canSplit) return false;
            _splitStart = Time.unscaledTime + delay;
            return true;
        }

        /// <summary>0 = 포갬, 1 = 다 벌어짐.</summary>
        float SplitAmount()
        {
            if (_splitStart < 0f) return 0f;
            float t = Time.unscaledTime - _splitStart;
            if (t < 0f) return 0f;
            if (t < SplitOut) return Ease(t / SplitOut);
            t -= SplitOut;
            if (t < SplitHold) return 1f;
            t -= SplitHold;
            if (t < SplitIn) return 1f - Ease(t / SplitIn);
            _splitStart = -1f;
            return 0f;
        }

        static float Ease(float x) => x * x * (3f - 2f * x);

        void EnsureHalo()
        {
            if (_halo != null) return;
            float size = Mathf.Max(trembleTarget.rect.width, 100f) * 0.85f;
            _halo = ToneMotion.MakeHalo(coreA.rectTransform, size);
        }

        static bool IsSense(CoreGlyph c) =>
            c == CoreGlyph.Light || c == CoreGlyph.Sound || c == CoreGlyph.Silence || c == CoreGlyph.Touch || c == CoreGlyph.Water;

        static void Set(Image img, Sprite s)
        {
            img.sprite = s;
            img.enabled = s != null;
        }

        /// <summary>⑤ 결의 몸짓 (ToneMotion). 일시정지한 도감에서도 움직이도록 unscaledTime.</summary>
        void Update()
        {
            var p = ToneMotion.Sample(_tone, Time.unscaledTime);
            float size = Mathf.Max(trembleTarget.rect.width, 1f);
            trembleTarget.anchoredPosition = _basePos + p.Offset * size;
            trembleTarget.localScale = Vector3.one * p.Scale;
            if (_canSplit && _coresCached)
            {
                float k = SplitAmount();
                var shift = new Vector2(SplitDistance * size * k, 0f);
                coreA.rectTransform.anchoredPosition = _aPos - shift;
                coreB.rectTransform.anchoredPosition = _bPos + shift;
                coreA.rectTransform.localScale = coreB.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, SplitScale, k);
            }
            var c = _toneColor;
            if (_mark == null)
            {
                _mark = ToneShapes.MakeMark(trembleTarget, Mathf.Clamp(size * 0.24f, 18f, 40f));
                // 상자 모서리는 문양 그림보다 한참 바깥이라 옆 버튼을 덮는다: 문양 테두리 바로 오른쪽 위에 붙인다
                _mark.rectTransform.anchorMin = _mark.rectTransform.anchorMax = new Vector2(MarkAnchor, MarkAnchor);
                _mark.rectTransform.anchoredPosition = Vector2.zero;
            }
            else _mark.rectTransform.sizeDelta = Vector2.one * Mathf.Clamp(size * 0.24f, 18f, 40f);
            ToneShapes.Refresh(_mark, coreA.sprite == null ? Tone.None : _tone, c, 0.95f);
            coreA.color = new Color(c.r, c.g, c.b, _alphaA * p.Alpha);
            coreB.color = new Color(c.r, c.g, c.b, _alphaB * p.Alpha);
            if (_halo != null)
            {
                // 크기는 매 프레임 문양 크기에 맞춘다 (만들 때 레이아웃이 덜 잡혀 작게 굳는 일을 막음)
                float haloSize = size * HaloRatio;
                _halo.rectTransform.anchorMin = _halo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _halo.rectTransform.anchoredPosition = Vector2.zero;
                _halo.rectTransform.sizeDelta = new Vector2(haloSize, haloSize);
                _halo.color = new Color(c.r, c.g, c.b, _tone == Tone.None || coreA.sprite == null ? 0f : p.HaloAlpha);
            }
        }
    }
}

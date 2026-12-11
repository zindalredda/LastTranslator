using LastTranslator.Core.Glyphs;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.Glyphs
{
    /// <summary>도감 결 칸의 작은 그림을 결의 몸짓대로 움직인다.</summary>
    public sealed class ToneIcon : MonoBehaviour
    {
        Tone _tone;
        Color _color;
        Image _img, _halo, _mark;
        RectTransform _rt;
        Vector2 _base;
        float _alpha;

        public void Init(Tone tone, Color color, float alpha)
        {
            _tone = tone;
            _color = color;
            _alpha = alpha;
            _img = GetComponent<Image>();
            _rt = (RectTransform)transform;
            _base = _rt.anchoredPosition;
            if (_halo == null) _halo = ToneMotion.MakeHalo(_rt, Mathf.Max(_rt.rect.width, 60f) * 1.25f);
        }

        void Update()
        {
            if (_img == null) return;
            var p = ToneMotion.Sample(_tone, Time.unscaledTime);
            float size = Mathf.Max(_rt.rect.width, 1f);
            _rt.anchoredPosition = _base + p.Offset * size;
            _rt.localScale = Vector3.one * p.Scale;
            _img.color = new Color(_color.r, _color.g, _color.b, _alpha * p.Alpha);
            _halo.color = new Color(_color.r, _color.g, _color.b, _alpha * p.HaloAlpha);
            if (_mark == null) _mark = ToneShapes.MakeMark(_rt, Mathf.Clamp(size * 0.42f, 14f, 30f));
            ToneShapes.Refresh(_mark, _tone, _color, _alpha);
        }
    }
}

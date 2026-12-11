using System.Collections.Generic;
using LastTranslator.Core.Glyphs;
using LastTranslator.Save;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.Glyphs
{
    /// <summary>
    /// 결 모양: 색만으로 결을 가리지 않도록 결마다 다른 작은 모양을 띄운다 (설정 "결 모양 표시").
    /// 맑음 꽉 찬 원 · 흐림 물결 세 줄 · 바람 마름모 · 열림 끊긴 고리 · 아픔 가시 별.
    /// 그림 파일 없이 처음 쓸 때 코드로 그린다. Figma "09 접근성" 초안.
    /// </summary>
    public static class ToneShapes
    {
        const int N = 64;
        static readonly Dictionary<Tone, Sprite> Cache = new Dictionary<Tone, Sprite>();
        static bool? _visible;

        /// <summary>설정에서 결 모양 표시가 켜져 있는지 (매 프레임 읽어도 되게 기억해 둔다).</summary>
        public static bool Visible
        {
            get
            {
                if (_visible == null)
                {
                    _visible = GameSettings.ShowToneMarks;
                    GameSettings.Changed += () => _visible = GameSettings.ShowToneMarks;
                }
                return _visible.Value;
            }
        }

        public static Sprite Of(Tone tone)
        {
            if (tone == Tone.None) return null;
            if (Cache.TryGetValue(tone, out var s) && s != null) return s;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // -1..1 좌표, 위가 +
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float d = Distance(tone, u, v); // 안쪽이 음수, 단위는 반지름 1 기준
                    float a = Mathf.Clamp01(0.5f - d * N * 0.5f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            s.name = "tone_mark_" + tone;
            Cache[tone] = s;
            return s;
        }

        static float Distance(Tone tone, float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            switch (tone)
            {
                case Tone.Clear: return r - 0.78f;
                case Tone.Wish: return (Mathf.Abs(u) + Mathf.Abs(v)) * 0.7071f - 0.62f;
                case Tone.Open:
                {
                    float ring = Mathf.Abs(r - 0.66f) - 0.17f;
                    float ang = Mathf.Abs(Mathf.Atan2(u, v)); // 위가 0
                    float gap = (0.55f - ang) * r;              // 위쪽 틈
                    return Mathf.Max(ring, gap);
                }
                case Tone.Pain:
                {
                    float ang = Mathf.Atan2(u, v);
                    float k = Mathf.Repeat(ang / (2f * Mathf.PI) * 5f, 1f);
                    float tri = Mathf.Abs(k - 0.5f) * 2f; // 0 = 가시 끝 방향 사이, 1 = 가시 끝
                    float edge = Mathf.Lerp(0.38f, 0.95f, tri * tri);
                    return (r - edge) * 0.6f;
                }
                case Tone.Cloudy:
                {
                    if (Mathf.Abs(u) > 0.86f) return Mathf.Abs(u) - 0.86f + 0.01f;
                    float best = 9f;
                    for (int i = -1; i <= 1; i++)
                    {
                        float c = i * 0.55f + 0.14f * Mathf.Sin(u * Mathf.PI * 1.6f);
                        best = Mathf.Min(best, Mathf.Abs(v - c) * 0.85f - 0.11f);
                    }
                    return best;
                }
                default: return 1f;
            }
        }

        /// <summary>parent 오른쪽 위에 결 모양 그림을 하나 만든다.</summary>
        public static Image MakeMark(RectTransform parent, float size)
        {
            var go = new GameObject("ToneMark", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-size * 0.35f, -size * 0.35f);
            rt.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        /// <summary>모양과 색을 맞추고 보일지 정한다.</summary>
        public static void Refresh(Image mark, Tone tone, Color color, float alpha)
        {
            if (mark == null) return;
            bool on = tone != Tone.None && Visible;
            mark.enabled = on;
            if (!on) return;
            mark.sprite = Of(tone);
            mark.color = new Color(color.r, color.g, color.b, alpha);
        }
    }
}

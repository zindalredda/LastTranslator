using LastTranslator.Core.Glyphs;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.Glyphs
{
    /// <summary>
    /// ⑤ 결의 움직임. 색만으로는 맑음/흐림이 잘 갈리지 않아서, 결마다 한눈에 다른 "몸짓"을 준다.
    ///   맑음: 멈춰 있고 또렷하다
    ///   흐림: 천천히 옅어졌다 짙어지며 옆으로 흐른다 (안개)
    ///   바람: 위아래로 둥실 떠오르며 부풀었다 줄어든다
    ///   열림: 좌우로 떨다가 뚝 멈춘다, 되풀이 (끝이 열린 물음)
    ///   아픔: 잘게 날카롭게 떨고, 이따금 움찔 커진다
    /// 거리는 문양 크기에 대한 비율이라 도감 칸처럼 작은 그림에서도 똑같이 보인다.
    /// 뒤에는 결의 색으로 은은한 후광을 깐다 (ToneMotion.Halo).
    /// </summary>
    public static class ToneMotion
    {
        public struct Pose
        {
            public Vector2 Offset; // 문양 크기 대비
            public float Scale;
            public float Alpha;
            public float HaloAlpha;
        }

        public static Pose Sample(Tone tone, float t)
        {
            var p = new Pose { Offset = Vector2.zero, Scale = 1f, Alpha = 1f, HaloAlpha = 0f };
            switch (tone)
            {
                case Tone.Clear:
                    p.HaloAlpha = 0.28f;
                    break;
                case Tone.Cloudy:
                    float fog = 0.5f + 0.5f * Mathf.Sin(t * 1.1f);
                    p.Offset = new Vector2(Mathf.Sin(t * 0.7f) * 0.03f, 0f);
                    p.Alpha = Mathf.Lerp(0.35f, 0.9f, fog);
                    p.HaloAlpha = Mathf.Lerp(0.18f, 0.42f, 1f - fog);
                    break;
                case Tone.Wish:
                    float lift = Mathf.Sin(t * 1.8f);
                    p.Offset = new Vector2(0f, lift * 0.035f);
                    p.Scale = 1f + 0.05f * lift;
                    p.HaloAlpha = 0.42f + 0.12f * lift;
                    break;
                case Tone.Open:
                    bool moving = Mathf.Repeat(t, 1.4f) < 0.8f;
                    p.Offset = moving ? new Vector2(Mathf.Sin(t * 16f) * 0.025f, 0f) : Vector2.zero;
                    p.HaloAlpha = moving ? 0.45f : 0.22f;
                    break;
                case Tone.Pain:
                    float flinch = Mathf.Repeat(t, 1.7f) < 0.12f ? 1f : 0f;
                    p.Offset = Random.insideUnitCircle * (0.018f + 0.02f * flinch);
                    p.Scale = 1f + 0.08f * flinch;
                    p.HaloAlpha = 0.42f + 0.3f * flinch;
                    break;
            }
            return p;
        }

        static Sprite _halo;

        /// <summary>가운데가 밝고 바깥으로 사라지는 둥근 후광 (실행 중에 한 번 만든다).</summary>
        public static Sprite Halo
        {
            get
            {
                if (_halo != null) return _halo;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
                tex.SetPixels32(px);
                tex.Apply();
                _halo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                return _halo;
            }
        }

        /// <summary>target 바로 뒤(같은 부모, 한 칸 앞 순서)에 후광 Image를 만든다.</summary>
        public static Image MakeHalo(RectTransform behind, float size)
        {
            var go = new GameObject("ToneHalo", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(behind.parent, false);
            rt.SetSiblingIndex(behind.GetSiblingIndex());
            rt.anchorMin = rt.anchorMax = behind.anchorMin == behind.anchorMax ? behind.anchorMin : new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = behind.anchoredPosition;
            rt.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<Image>();
            img.sprite = Halo;
            img.raycastTarget = false;
            img.color = Color.clear;
            return img;
        }
    }
}

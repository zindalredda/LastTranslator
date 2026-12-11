using System;
using System.Collections;
using System.Collections.Generic;
using LastTranslator.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace LastTranslator.UI
{
    /// <summary>
    /// 대본의 # fx: 연출 (피그마 "08 화면 연출 초안"의 A~H 묶음).
    /// 배경 바로 위 한 겹(FxLayer)에 그리고, 장면이 바뀌거나 새로 불러오면 모두 지운다.
    /// 그림은 Art/Fx/fx_*.png (Tools/ArtGen/gen_fx.py). '움직임 줄이기'를 켜면 흔들림·떨림을 약하게 한다.
    /// </summary>
    public sealed partial class ScreenFx
    {
        [SerializeField] Sprite[] fxSprites;     // fx_hand, fx_bust, fx_dot, fx_ring, fx_ship, fx_vignette, fx_beam
        [SerializeField] DialogueView dialogue;  // 이름표 깜빡임, 밑줄, 또렷해짐

        RectTransform _fxRoot;
        readonly List<Coroutine> _fxRuns = new List<Coroutine>();

        static readonly Color Teal = new Color(0.247f, 0.820f, 0.769f);
        static readonly Color Gold = new Color(0.910f, 0.757f, 0.353f);
        static readonly Color Red = new Color(0.878f, 0.337f, 0.294f);
        static readonly Color Paper = new Color(0.929f, 0.902f, 0.839f);
        static readonly Color Gray = new Color(0.541f, 0.580f, 0.620f);
        static readonly Color Ink = new Color(0.043f, 0.067f, 0.094f);
        static bool Calm => GameSettings.ReduceMotion;

        static readonly Dictionary<string, Func<ScreenFx, IEnumerator>> Effects = new Dictionary<string, Func<ScreenFx, IEnumerator>>
        {
            // A 손 · 거울
            { "hand_delay_2f", f => f.HandDelay(2) },
            { "hand_delay_4f", f => f.HandDelay(4) },
            { "hand_delay_10f", f => f.HandDelay(10) },
            { "hand_tremor", f => f.HandTremor() },
            { "hands_overlap", f => f.HandsOverlap() },
            { "echo_hand_overlay", f => f.EchoHandOverlay() },
            { "mirror_delay", f => f.Mirror(0) },
            { "mirror_linger", f => f.Mirror(1) },
            { "mirror_sync", f => f.Mirror(2) },
            { "mirror_turn_first", f => f.Mirror(3) },
            // B 정우의 빛
            { "jungwoo_hand_on_window", f => f.HandOnWindow() },
            { "jungwoo_hand_pause", f => f.Trail(Glyph(), Teal, 2.4f, stopAt: 0.55f) },
            { "jungwoo_light_trail", f => f.Trail(Glyph(), Teal, 3f) },
            { "jungwoo_new_stroke", f => f.NewStroke() },
            // C 꿈
            { "dream_underwater", f => f.Underwater() },
            { "dream_lighthouse", f => f.Lighthouse() },
            { "dream_jungwoo", f => f.DreamJungwoo() },
            { "edge_blur", f => f.EdgeBlur() },
            // D 기억 · 환영
            { "memory_many", f => f.MemoryMany() },
            { "memory_pain", f => f.MemoryPain() },
            { "vision_full", f => f.VisionFull() },
            { "vision_ship_shadow", f => f.ShipShadow() },
            { "echo_silhouette_flash", f => f.SilhouetteFlash() },
            { "glyph_highlight_scatter", f => f.Scatter() },
            // E 화면 속 글
            { "news_literal", f => f.News("종말 선언", "해안 도시 대피 행렬 · 증시 폭락", Red, "코러스 메시지 '모두 끝' 직역 공개  ·  각국 비상 회의 소집  ·  해안 도로 정체") },
            { "news_softened", f => f.News("변화란 무엇인가", "특별 토론 · 코러스 메시지 해석 엇갈려", new Color(0.23f, 0.35f, 0.47f), "\"끝은 변화를 뜻할 수도\"  ·  종교계·학계 해석 분분  ·  시장은 관망세") },
            { "news_distorted", f => f.News("인류의 첫 친구", "전국 축하 집회 · 번역가 윤해원", new Color(0.72f, 0.54f, 0.18f), "광장마다 환영 인파  ·  \"우리는 혼자가 아니다\"  ·  기념우표 발행 검토") },
            { "news_timeout", f => f.News("번역가는 왜 침묵했나", "공황 확산 · 첫 협상 응답 없이 끝나", Red, "생필품 사재기  ·  위원회 \"답변 준비 중이었다\"  ·  해안 지역 대피 권고") },
            { "babel_subtitles", f => f.BabelSubtitles() },
            { "strike_clock_passes", f => f.StrikeClock() },
            { "credits_roll", f => f.Credits() },
            // F 전환 · 회상
            { "camera_to_ward_window", f => f.Overlay("ward_7", Color.white, 0.9f, 1.4f, 3.2f, slide: 220f) },
            { "flashback_ch1_name", f => f.Overlay("ward_7", new Color(0.86f, 0.74f, 0.58f), 0.7f, 0.25f, 1.6f, flash: true) },
            { "count_blur", f => f.CountBlur() },
            // G 대사 창
            { "nameplate_flicker_once", f => f.Dialogue(d => d.FlickerName(1)) },
            { "nameplate_flicker_twice", f => f.Dialogue(d => d.FlickerName(2)) },
            { "text_sharpen", f => f.Dialogue(d => d.Sharpen()) },
            { "underline_untranslatable", f => f.Dialogue(d => d.Underline("인류")) },
            // H 게이지 · 안내
            { "trust_down", f => f.TrustDown() },
            { "anchor_ripple_calm", f => f.RippleCalm() },
            { "move_tutorial", f => f.MoveTutorial() },
        };

        /// <summary>화면 연출이 있는 fx인가 (테스트: 대본의 fx가 모두 처리되는지).</summary>
        public static bool Handles(string id) => BasicFx.Contains(id) || Effects.ContainsKey(id);
        static readonly HashSet<string> BasicFx = new HashSet<string> { "disconnect_white", "connect_start", "intensity4_shake", "intensity4_shake_private" };

        bool TryEffect(string id)
        {
            if (!Effects.TryGetValue(id, out var make)) return false;
            _fxRuns.Add(StartCoroutine(make(this)));
            return true;
        }

        /// <summary>장면 전환·불러오기: 남은 연출을 모두 지운다.</summary>
        public void ClearFx()
        {
            foreach (var c in _fxRuns) if (c != null) StopCoroutine(c);
            _fxRuns.Clear();
            if (_fxRoot == null) return;
            for (int i = _fxRoot.childCount - 1; i >= 0; i--) Destroy(_fxRoot.GetChild(i).gameObject);
        }

        // ── 그리는 도구 ─────────────────────────

        RectTransform Root
        {
            get
            {
                if (_fxRoot != null) return _fxRoot;
                _fxRoot = new GameObject("FxLayer", typeof(RectTransform)).GetComponent<RectTransform>();
                var parent = background.transform.parent;
                _fxRoot.SetParent(parent, false);
                _fxRoot.SetSiblingIndex(background.transform.GetSiblingIndex() + 1);
                _fxRoot.anchorMin = Vector2.zero;
                _fxRoot.anchorMax = Vector2.one;
                _fxRoot.offsetMin = _fxRoot.offsetMax = Vector2.zero;
                return _fxRoot;
            }
        }

        Sprite Fx(string name)
        {
            if (fxSprites != null)
                foreach (var s in fxSprites)
                    if (s != null && s.name == name) return s;
            return null;
        }

        Image Img(string sprite, Color c, Vector2 pos, Vector2 size, Transform parent = null)
        {
            var go = new GameObject(sprite ?? "Rect", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent != null ? parent : Root, false);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? Fx(sprite) : null;
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        Image FullRect(Color c)
        {
            var img = Img(null, c, Vector2.zero, Vector2.zero);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return img;
        }

        TMP_Text Txt(string s, float size, Color c, Vector2 pos, Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.Center, Transform parent = null, bool serif = false)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            var t = go.GetComponent<TextMeshProUGUI>();
            t.rectTransform.SetParent(parent != null ? parent : Root, false);
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = box;
            t.font = serif && titleCard != null ? titleCard.font : locationLabel.font;
            t.fontSize = size;
            t.color = c;
            t.alignment = align;
            t.raycastTarget = false;
            t.text = LastTranslator.Localization.Loc.Rich(s);
            return t;
        }

        static void Alpha(Graphic g, float a)
        {
            var c = g.color;
            c.a = a;
            g.color = c;
        }

        static IEnumerator Fade(Graphic g, float from, float to, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                if (g == null) yield break;
                Alpha(g, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            if (g != null) Alpha(g, to);
        }

        /// <summary>여러 그림을 함께 지우고 없앤다.</summary>
        static IEnumerator FadeOut(float seconds, params Graphic[] gs)
        {
            var start = new float[gs.Length];
            for (int i = 0; i < gs.Length; i++) start[i] = gs[i] != null ? gs[i].color.a : 0;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                for (int i = 0; i < gs.Length; i++) if (gs[i] != null) Alpha(gs[i], start[i] * (1 - t / seconds));
                yield return null;
            }
            foreach (var g in gs) if (g != null) Destroy(g.gameObject);
        }

        static float Ease(float t) => t * t * (3 - 2 * t);

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
        }

        // ── A 손 · 거울 ─────────────────────────

        /// <summary>손이 올라오고 푸른 잔상이 n프레임만큼 늦게 따라온다. 10프레임은 잔상이 먼저 움직이고 빛 점을 남긴다.</summary>
        IEnumerator HandDelay(int frames)
        {
            bool leads = frames >= 10;
            float lag = frames * 0.05f;
            var ghost = Img("fx_hand", new Color(Teal.r, Teal.g, Teal.b, 0.45f), new Vector2(0, -420), new Vector2(220, 330));
            var hand = Img("fx_hand", new Color(Paper.r, Paper.g, Paper.b, 0.8f), new Vector2(0, -420), new Vector2(220, 330));
            Vector2 P(float t)
            {
                if (t < 1.2f) return new Vector2(0, Mathf.Lerp(-420, -40, Ease(Mathf.Clamp01(t / 1.2f))));
                float s = t - 1.2f;
                return new Vector2(Mathf.Sin(s * 1.8f) * 70f, -40 + Mathf.Sin(s * 1.1f) * 20f);
            }
            float last = -1f;
            for (float t = 0; t < 4f; t += Time.deltaTime)
            {
                hand.rectTransform.anchoredPosition = P(t);
                var gp = P(Mathf.Max(0, leads ? t + lag : t - lag));
                ghost.rectTransform.anchoredPosition = gp;
                if (leads && t > 1.2f && t - last > 0.12f)
                {
                    last = t;
                    var d = Img("fx_dot", new Color(Teal.r, Teal.g, Teal.b, 0.9f), gp + new Vector2(0, 150), new Vector2(26, 26));
                    StartCoroutine(FadeOut(2.5f, d));
                }
                yield return null;
            }
            yield return FadeOut(0.8f, hand, ghost);
        }

        IEnumerator HandTremor()
        {
            var hand = Img("fx_hand", new Color(Paper.r, Paper.g, Paper.b, 0.75f), new Vector2(0, -60), new Vector2(220, 330));
            float amp = Calm ? 1.5f : 6f;
            for (float t = 0; t < 2.8f; t += Time.deltaTime)
            {
                hand.rectTransform.anchoredPosition = new Vector2(0, -60) + Random.insideUnitCircle * amp * (1 - t / 3.5f);
                yield return null;
            }
            yield return FadeOut(0.8f, hand);
        }

        IEnumerator HandsOverlap()
        {
            var a = Img("fx_hand", new Color(Paper.r, Paper.g, Paper.b, 0.7f), new Vector2(-560, -40), new Vector2(220, 330));
            var b = Img("fx_hand", new Color(Teal.r, Teal.g, Teal.b, 0.55f), new Vector2(560, -40), new Vector2(220, 330));
            b.rectTransform.localScale = new Vector3(-1, 1, 1);
            for (float t = 0; t < 2.2f; t += Time.deltaTime)
            {
                float e = Ease(t / 2.2f);
                a.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-560, -8, e), -40);
                b.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(560, 8, e), -40);
                yield return null;
            }
            yield return Wait(1.6f);
            yield return FadeOut(1f, a, b);
        }

        IEnumerator EchoHandOverlay()
        {
            var hand = Img("fx_hand", new Color(Paper.r, Paper.g, Paper.b, 0.75f), new Vector2(0, -50), new Vector2(220, 330));
            var echo = Img("fx_hand", new Color(Teal.r, Teal.g, Teal.b, 0f), new Vector2(10, -42), new Vector2(232, 348));
            for (float t = 0; t < 3.2f; t += Time.deltaTime)
            {
                Alpha(echo, Mathf.Clamp01(t / 1.2f) * 0.6f);
                float s = 1f + (Calm ? 0 : Mathf.Sin(t * 2.4f) * 0.03f);
                echo.rectTransform.localScale = new Vector3(s, s, 1);
                yield return null;
            }
            yield return FadeOut(1f, hand, echo);
        }

        /// <summary>거울 속 상반신. 0 늦게 따라옴, 1 혼자 남음, 2 박자가 맞음, 3 먼저 돌아봄.</summary>
        IEnumerator Mirror(int mode)
        {
            var size = new Vector2(420, 420);
            var self = Img("fx_bust", new Color(Paper.r, Paper.g, Paper.b, 0.22f), new Vector2(0, -60), size);
            var mirror = Img("fx_bust", new Color(Teal.r, Teal.g, Teal.b, 0.4f), new Vector2(0, -60), size);
            float sway = Calm ? 18f : 46f;
            float X(float t) => Mathf.Sin(t * 1.5f) * sway;
            switch (mode)
            {
                case 0: // 반 박자 늦게
                    for (float t = 0; t < 3.6f; t += Time.deltaTime)
                    {
                        self.rectTransform.anchoredPosition = new Vector2(X(t), -60);
                        mirror.rectTransform.anchoredPosition = new Vector2(X(Mathf.Max(0, t - 0.5f)), -60);
                        yield return null;
                    }
                    break;
                case 1: // 나는 나가는데 거울 속은 남는다
                    yield return Wait(0.6f);
                    yield return Fade(self, self.color.a, 0f, 0.6f);
                    yield return Wait(2.2f);
                    break;
                case 2: // 어긋남이 사라진다
                    for (float t = 0; t < 2.4f; t += Time.deltaTime)
                    {
                        float lag = Mathf.Lerp(0.6f, 0f, Ease(Mathf.Clamp01(t / 1.8f)));
                        self.rectTransform.anchoredPosition = new Vector2(X(t), -60);
                        mirror.rectTransform.anchoredPosition = new Vector2(X(Mathf.Max(0, t - lag)), -60);
                        yield return null;
                    }
                    yield return Fade(mirror, 0.4f, 0.8f, 0.25f);
                    yield return Fade(mirror, 0.8f, 0.4f, 0.6f);
                    break;
                default: // 거울 속이 먼저 돌아본다
                    yield return Wait(0.3f);
                    yield return Turn(mirror.rectTransform, 0.4f);
                    yield return Wait(0.9f);
                    yield return Turn(self.rectTransform, 0.4f);
                    yield return Wait(1.2f);
                    break;
            }
            yield return FadeOut(1f, self, mirror);
        }

        static IEnumerator Turn(RectTransform rt, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                rt.localScale = new Vector3(Mathf.Cos(Mathf.PI * t / seconds), 1, 1);
                yield return null;
            }
            rt.localScale = new Vector3(-1, 1, 1);
        }

        // ── B 정우의 빛 ─────────────────────────

        /// <summary>문양 하나: 원 한 바퀴와 가로지르는 획. 좌표는 화면 가운데 기준.</summary>
        static Vector2[] Glyph(Vector2 center = default, float r = 150f)
        {
            var pts = new List<Vector2>();
            if (center == default) center = new Vector2(120, 140);
            for (int i = 0; i <= 40; i++)
            {
                float a = Mathf.PI * 0.5f + i / 40f * Mathf.PI * 2f;
                pts.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            for (int i = 0; i <= 14; i++) pts.Add(center + new Vector2(Mathf.Lerp(-r * 0.6f, r * 0.6f, i / 14f), Mathf.Lerp(r * 0.3f, -r * 0.3f, i / 14f)));
            return pts.ToArray();
        }

        /// <summary>빛 점이 획을 따라 그려진다. stopAt이 1보다 작으면 거기서 멈추고 마지막 점이 맴돈다.</summary>
        IEnumerator Trail(Vector2[] path, Color color, float seconds, float stopAt = 1f, float hold = 2f)
        {
            var dots = new List<Graphic>();
            int end = Mathf.Max(1, Mathf.RoundToInt((path.Length - 1) * stopAt));
            float step = seconds / path.Length;
            for (int i = 0; i <= end; i++)
            {
                dots.Add(Img("fx_dot", new Color(color.r, color.g, color.b, 0.9f), path[i], new Vector2(30, 30)));
                yield return Wait(step);
            }
            if (stopAt < 1f)
            {
                var last = dots[dots.Count - 1];
                for (float t = 0; t < hold; t += Time.deltaTime)
                {
                    float s = 1.4f + Mathf.Sin(t * 6f) * 0.3f;
                    last.rectTransform.localScale = new Vector3(s, s, 1);
                    yield return null;
                }
            }
            else yield return Wait(hold);
            yield return FadeOut(1.2f, dots.ToArray());
        }

        IEnumerator HandOnWindow()
        {
            var glow = Img("fx_dot", new Color(Teal.r, Teal.g, Teal.b, 0f), new Vector2(520, 120), new Vector2(360, 360));
            var hand = Img("fx_hand", new Color(Paper.r, Paper.g, Paper.b, 0.45f), new Vector2(520, 100), new Vector2(170, 255));
            for (float t = 0; t < 4f; t += Time.deltaTime)
            {
                Alpha(glow, (Mathf.Sin(t * 2.6f) * 0.5f + 0.5f) * 0.45f);
                yield return null;
            }
            yield return FadeOut(1f, glow, hand);
        }

        IEnumerator NewStroke()
        {
            var old = Glyph();
            yield return Trail(old, Teal, 1.2f, hold: 0f);
            var c = new Vector2(120, 140);
            var stroke = new Vector2[16];
            for (int i = 0; i < 16; i++) stroke[i] = c + new Vector2(170 + i * 9f, -120 + i * 16f);
            yield return Trail(stroke, Gold, 2.2f, hold: 2.4f);
        }

        IEnumerator DreamJungwoo()
        {
            var dark = FullRect(new Color(0.02f, 0.05f, 0.09f, 0f));
            yield return Fade(dark, 0f, 0.45f, 1f);
            yield return Trail(Glyph(new Vector2(0, 120), 170f), Teal, 3.5f, hold: 6f);
            yield return FadeOut(1f, dark);
        }

        // ── C 꿈 ─────────────────────────────

        IEnumerator Underwater()
        {
            var water = FullRect(new Color(0.04f, 0.23f, 0.35f, 0f));
            yield return Fade(water, 0f, 0.42f, 1.2f);
            var bubbles = new List<(Image img, float speed, float phase)>();
            for (int i = 0; i < 18; i++)
            {
                float s = Random.Range(10f, 26f);
                var b = Img("fx_dot", new Color(0.62f, 0.85f, 0.91f, Random.Range(0.3f, 0.7f)), new Vector2(Random.Range(-900f, 900f), Random.Range(-260f, 520f)), new Vector2(s, s));
                bubbles.Add((b, Random.Range(25f, 70f), Random.Range(0f, 6f)));
            }
            for (float t = 0; t < 30f; t += Time.deltaTime)
            {
                Alpha(water, 0.42f + Mathf.Sin(t * 0.9f) * (Calm ? 0.02f : 0.07f));
                foreach (var (img, speed, phase) in bubbles)
                {
                    var p = img.rectTransform.anchoredPosition;
                    p.y += speed * Time.deltaTime;
                    p.x += Mathf.Sin(t + phase) * 12f * Time.deltaTime;
                    if (p.y > 560) p.y = -260;
                    img.rectTransform.anchoredPosition = p;
                }
                yield return null;
            }
        }

        IEnumerator Lighthouse()
        {
            var src = new Vector2(-620, 150);
            var beam = Img("fx_beam", new Color(1f, 0.91f, 0.66f, 0.28f), src, new Vector2(1400, 420));
            beam.rectTransform.pivot = new Vector2(0, 0.5f);
            var lamp = Img("fx_dot", new Color(1f, 0.85f, 0.5f, 0.9f), src, new Vector2(70, 70));
            for (float t = 0; t < 30f; t += Time.deltaTime)
            {
                beam.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * (Calm ? 0.25f : 0.5f)) * 22f - 6f);
                // 2.6초마다 세 번 짧게
                float c = t % 2.6f;
                bool on = c > 1.1f || (int)(c / 0.18f) % 2 == 0;
                Alpha(lamp, on ? 0.95f : 0.15f);
                Alpha(beam, on ? 0.28f : 0.08f);
                yield return null;
            }
        }

        IEnumerator EdgeBlur()
        {
            var v = Img("fx_vignette", new Color(0.02f, 0.06f, 0.1f, 0f), Vector2.zero, Vector2.zero);
            var rt = v.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            yield return Fade(v, 0f, 0.92f, 2.2f);
            yield return Wait(6f);
            yield return FadeOut(1.5f, v);
        }

        IEnumerator CountBlur()
        {
            var words = new[] { "하나", "둘" };
            var shown = new List<Graphic>();
            for (int i = 0; i < words.Length; i++)
            {
                var t = Txt(words[i], 64, new Color(Paper.r, Paper.g, Paper.b, 0f), new Vector2(-220 + i * 220, 150), new Vector2(240, 100), serif: true);
                shown.Add(t);
                yield return Fade(t, 0f, 0.85f, 0.5f);
                yield return Wait(0.5f);
            }
            // "셋"은 끝내 또렷해지지 않는다: 여러 겹이 흔들리며 흐려진다
            var ghosts = new List<TMP_Text>();
            for (int k = 0; k < 4; k++)
                ghosts.Add(Txt("셋", 64, new Color(Paper.r, Paper.g, Paper.b, 0.18f), new Vector2(220, 150), new Vector2(240, 100), serif: true));
            shown.AddRange(ghosts);
            for (float t = 0; t < 2.6f; t += Time.deltaTime)
            {
                for (int k = 0; k < ghosts.Count; k++)
                    ghosts[k].rectTransform.anchoredPosition = new Vector2(220, 150) + new Vector2(Mathf.Sin(t * 3 + k * 1.7f), Mathf.Cos(t * 2.3f + k)) * (Calm ? 4f : 12f);
                for (int i = 0; i < 2; i++) Alpha(shown[i], 0.85f * (1 - t / 3.4f));
                yield return null;
            }
            yield return FadeOut(1f, shown.ToArray());
        }

        // ── D 기억 · 환영 ────────────────────────

        static readonly Color[] Lights =
        {
            Teal, Gold, new Color(0.435f, 0.659f, 1f), new Color(0.88f, 0.34f, 0.29f), new Color(0.725f, 0.55f, 0.94f),
        };

        List<Image> Scatter(int count, float alpha, float minSize, float maxSize)
        {
            var list = new List<Image>();
            for (int i = 0; i < count; i++)
            {
                float s = Random.Range(minSize, maxSize);
                var c = Lights[i % Lights.Length];
                list.Add(Img("fx_dot", new Color(c.r, c.g, c.b, alpha), new Vector2(Random.Range(-900f, 900f), Random.Range(-230f, 500f)), new Vector2(s, s)));
            }
            return list;
        }

        /// <summary>수많은 빛이 저마다 다른 색, 다른 박자로.</summary>
        IEnumerator MemoryMany()
        {
            var dots = Scatter(46, 0f, 20f, 54f);
            var rate = new float[dots.Count];
            for (int i = 0; i < rate.Length; i++) rate[i] = Random.Range(0.8f, 3.2f);
            for (float t = 0; t < 9f; t += Time.deltaTime)
            {
                float fade = Mathf.Clamp01(t / 1.2f);
                for (int i = 0; i < dots.Count; i++) Alpha(dots[i], fade * (0.45f + 0.4f * Mathf.Sin(t * rate[i] + i)));
                yield return null;
            }
            yield return FadeOut(1.2f, dots.ToArray());
        }

        /// <summary>빛들이 부딪치고, 닿지 못한 빛이 혼자 어두워진다.</summary>
        IEnumerator MemoryPain()
        {
            var dots = Scatter(30, 0.8f, 24f, 48f);
            var target = new Vector2[dots.Count];
            var start = new Vector2[dots.Count];
            for (int i = 0; i < dots.Count; i++)
            {
                start[i] = dots[i].rectTransform.anchoredPosition;
                target[i] = i % 3 == 0 ? start[i] : Vector2.Lerp(start[i], new Vector2(0, 150), 0.6f) + Random.insideUnitCircle * 60f;
            }
            for (float t = 0; t < 2.4f; t += Time.deltaTime)
            {
                for (int i = 0; i < dots.Count; i++)
                    dots[i].rectTransform.anchoredPosition = Vector2.Lerp(start[i], target[i], Ease(t / 2.4f)) + (Calm ? Vector2.zero : Random.insideUnitCircle * 3f);
                yield return null;
            }
            var flash = Img("fx_dot", new Color(Red.r, Red.g, Red.b, 0.6f), new Vector2(0, 150), new Vector2(520, 520));
            StartCoroutine(FadeOut(0.8f, flash));
            for (float t = 0; t < 3f; t += Time.deltaTime)
            {
                for (int i = 0; i < dots.Count; i += 3) dots[i].color = Color.Lerp(dots[i].color, new Color(0.15f, 0.18f, 0.22f, 0.5f), Time.deltaTime * 1.5f);
                yield return null;
            }
            yield return FadeOut(1.2f, dots.ToArray());
        }

        /// <summary>끝없는 빛 무리가 가장자리부터 꺼지고, 몇 줄기가 바깥(지구)으로 뻗는다.</summary>
        IEnumerator VisionFull()
        {
            var dark = FullRect(new Color(0.01f, 0.03f, 0.06f, 0f));
            yield return Fade(dark, 0f, 0.6f, 0.8f);
            var dots = Scatter(110, 0.85f, 10f, 30f);
            dots.Sort((a, b) => b.rectTransform.anchoredPosition.sqrMagnitude.CompareTo(a.rectTransform.anchoredPosition.sqrMagnitude));
            yield return Wait(1.2f);
            for (int i = 0; i < dots.Count - 12; i++)
            {
                StartCoroutine(Fade(dots[i], dots[i].color.a, 0.04f, 0.6f));
                if (i % 4 == 0) yield return null;
            }
            var earth = Img("fx_dot", new Color(0.435f, 0.659f, 1f, 0f), new Vector2(820, 380), new Vector2(60, 60));
            StartCoroutine(Fade(earth, 0f, 0.9f, 1.5f));
            var streaks = new List<Graphic> { earth, dark };
            for (int k = dots.Count - 12; k < dots.Count; k += 3)
            {
                var from = dots[k].rectTransform.anchoredPosition;
                for (int s = 1; s <= 12; s++)
                {
                    streaks.Add(Img("fx_dot", new Color(Teal.r, Teal.g, Teal.b, 0.7f), Vector2.Lerp(from, new Vector2(820, 380), s / 13f), new Vector2(14, 14)));
                    yield return Wait(0.03f);
                }
            }
            yield return Wait(4f);
            streaks.AddRange(dots);
            yield return FadeOut(1.5f, streaks.ToArray());
        }

        IEnumerator ShipShadow()
        {
            var tint = FullRect(new Color(Red.r, Red.g, Red.b, 0f));
            var layers = new List<Image>();
            for (int k = 2; k >= 0; k--)
                layers.Add(Img("fx_ship", new Color(0.01f, 0.02f, 0.04f, k == 0 ? 0.92f : 0.3f), new Vector2(-1500, 40 + k * 18), new Vector2(1100, 367)));
            for (float t = 0; t < 3.4f; t += Time.deltaTime)
            {
                float e = Ease(t / 3.4f);
                for (int k = 0; k < layers.Count; k++)
                {
                    var p = new Vector2(Mathf.Lerp(-1500, -60 + (2 - k) * 40, e), 40 + (2 - k) * 18);
                    if (!Calm) p += Random.insideUnitCircle * 2f * e;
                    layers[k].rectTransform.anchoredPosition = p;
                }
                Alpha(tint, (Mathf.Sin(t * 4f) * 0.5f + 0.5f) * 0.18f * e);
                yield return null;
            }
            yield return Wait(1.5f);
            var all = new List<Graphic>(layers) { tint };
            yield return FadeOut(1.2f, all.ToArray());
        }

        IEnumerator SilhouetteFlash()
        {
            var s = Img("fx_bust", new Color(Teal.r, Teal.g, Teal.b, 0f), new Vector2(160, -20), new Vector2(520, 520));
            yield return Fade(s, 0f, 0.5f, 0.25f);
            yield return Fade(s, 0.5f, 0f, 0.7f);
            Destroy(s.gameObject);
        }

        IEnumerator Scatter()
        {
            var c = new Vector2(0, 150);
            var ring = Img("fx_ring", new Color(Gold.r, Gold.g, Gold.b, 0.8f), c, new Vector2(240, 240));
            var bits = new List<Image>();
            for (int i = 0; i < 10; i++) bits.Add(Img("fx_dot", new Color(Gold.r, Gold.g, Gold.b, 0.9f), c, new Vector2(24, 24)));
            for (float t = 0; t < 2.2f; t += Time.deltaTime)
            {
                float s = 0.7f + (t % 1.1f) / 1.1f * 0.8f;
                ring.rectTransform.localScale = new Vector3(s, s, 1);
                Alpha(ring, 0.8f * (1 - (t % 1.1f) / 1.1f));
                for (int i = 0; i < bits.Count; i++)
                {
                    float a = i / (float)bits.Count * Mathf.PI * 2;
                    bits[i].rectTransform.anchoredPosition = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Ease(Mathf.Clamp01(t / 1.6f)) * 260f;
                }
                yield return null;
            }
            var all = new List<Graphic>(bits) { ring };
            yield return FadeOut(0.8f, all.ToArray());
        }

        // ── E 화면 속 글 ─────────────────────────

        IEnumerator News(string headline, string sub, Color bar, string ticker)
        {
            var tv = Img(null, new Color(0.03f, 0.05f, 0.07f, 0.94f), new Vector2(0, 150), new Vector2(980, 470));
            var t = tv.transform;
            var screen = Img(null, new Color(0.08f, 0.13f, 0.18f, 1f), new Vector2(0, 10), new Vector2(940, 410), t);
            var live = Txt("● LIVE", 20, Red, new Vector2(-380, 175), new Vector2(160, 30), TextAlignmentOptions.Left, t);
            var subT = Txt(sub, 24, Gray, new Vector2(0, -60), new Vector2(880, 36), TextAlignmentOptions.Left, t);
            var barI = Img(null, bar, new Vector2(0, -115), new Vector2(940, 70), t);
            var tag = Txt("속보", 26, Paper, new Vector2(-400, -115), new Vector2(100, 60), TextAlignmentOptions.Center, t);
            var head = Txt(headline, 40, Color.white, new Vector2(70, -115), new Vector2(760, 64), TextAlignmentOptions.Left, t);
            head.fontStyle = FontStyles.Bold;
            var tickBg = Img(null, new Color(0, 0, 0, 0.8f), new Vector2(0, -172), new Vector2(940, 40), t);
            tickBg.gameObject.AddComponent<RectMask2D>();
            var tick = Txt(ticker + "        " + ticker, 20, Paper, new Vector2(0, 0), new Vector2(2400, 40), TextAlignmentOptions.Left, tickBg.transform);
            var parts = new Graphic[] { tv, screen, live, subT, barI, tag, head, tickBg, tick };
            var target = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++) { target[i] = parts[i].color.a; Alpha(parts[i], 0); }
            for (float u = 0; u < 9f; u += Time.deltaTime)
            {
                float a = Mathf.Clamp01(u / 0.5f);
                for (int i = 0; i < parts.Length; i++) Alpha(parts[i], target[i] * a);
                Alpha(live, (Mathf.Sin(u * 4f) > 0 ? 1f : 0.3f) * a);
                tick.rectTransform.anchoredPosition = new Vector2(700 - (u * 90f) % 1400f, 0);
                yield return null;
            }
            yield return FadeOut(1f, parts);
        }

        IEnumerator BabelSubtitles()
        {
            var strip = Img(null, new Color(0, 0, 0, 0.75f), new Vector2(0, -170), new Vector2(1400, 92));
            var head = Txt("BABEL · 자동 번역 · 신뢰도 63.0%", 18, Gray, new Vector2(0, 24), new Vector2(1340, 26), TextAlignmentOptions.Left, strip.transform);
            var line = Txt("", 30, Paper, new Vector2(0, -12), new Vector2(1340, 44), TextAlignmentOptions.Left, strip.transform);
            const string text = "▶ 모두 끝. 우리는 공격하지 않는다. 원한다. 끝.";
            for (int i = 1; i <= text.Length; i++)
            {
                line.text = text.Substring(0, i);
                yield return Wait(0.06f);
            }
            yield return Wait(6f);
            yield return FadeOut(1f, strip, head, line);
        }

        IEnumerator StrikeClock()
        {
            var label = Txt("사격 예정 시각", 26, Gray, new Vector2(0, 250), new Vector2(600, 40));
            var clock = Txt("17:59:57", 130, Paper, new Vector2(0, 140), new Vector2(900, 170));
            for (int s = 57; s <= 66; s++)
            {
                int m = s >= 60 ? 0 : 59, sec = s % 60, h = s >= 60 ? 18 : 17;
                clock.text = $"{h:00}:{m:00}:{sec:00}";
                clock.color = s == 60 ? Red : Paper;
                if (s == 61) label.text = "아무도 쏘지 않는다";
                yield return Wait(0.7f);
            }
            yield return Wait(1.5f);
            yield return FadeOut(1.2f, label, clock);
        }

        IEnumerator Credits()
        {
            var dark = FullRect(new Color(0, 0, 0, 0f));
            yield return Fade(dark, 0f, 0.85f, 1.2f);
            string maker = string.IsNullOrEmpty(Application.companyName) ? "" : Application.companyName;
            string body =
                "<size=60>마지막 번역가</size>\n\n\n" +
                "<color=#8A949E>만든 사람</color>\n" + maker + "\n\n" +
                "<color=#8A949E>이야기 · 퍼즐 · 그림 · 소리</color>\n" + maker + "\n\n" +
                "<color=#8A949E>엔진</color>\nUnity\n\n" +
                "<color=#8A949E>대본 언어</color>\nink (inkle)\n\n" +
                "<color=#8A949E>글꼴</color>\nNoto Sans KR · Noto Serif KR (Adobe · Google, OFL)\n\n\n" +
                "끝까지 들어 주셔서 고맙습니다.";
            var roll = Txt(body, 34, Paper, new Vector2(0, -900), new Vector2(1200, 1400), TextAlignmentOptions.Top, serif: true);
            for (float t = 0; t < 26f; t += Time.deltaTime)
            {
                roll.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(-1150, 1300, t / 26f));
                yield return null;
            }
            yield return FadeOut(1.5f, roll, dark);
        }

        // ── F 전환 · 회상 ────────────────────────

        IEnumerator Overlay(string scene, Color tint, float alpha, float fadeIn, float hold, float slide = 0f, bool flash = false)
        {
            var sprite = FindBackground(scene);
            var img = Img(null, new Color(tint.r, tint.g, tint.b, 0f), Vector2.zero, Vector2.zero);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.sprite = sprite;
            img.preserveAspect = false;
            if (sprite == null) img.color = new Color(0.11f, 0.16f, 0.18f, 0f);
            if (flash) StartCoroutine(Flash(Color.white, 0.35f, Calm ? 0.2f : 0.5f));
            for (float t = 0; t < fadeIn; t += Time.deltaTime)
            {
                float e = Ease(t / fadeIn);
                Alpha(img, alpha * e);
                rt.anchoredPosition = new Vector2(slide * (1 - e), 0);
                yield return null;
            }
            rt.anchoredPosition = Vector2.zero;
            yield return Wait(hold);
            yield return FadeOut(1f, img);
        }

        // ── G 대사 창 ───────────────────────────

        IEnumerator Dialogue(Action<DialogueView> act)
        {
            yield return null; // 같은 줄의 글이 대사 창에 들어간 다음에
            if (dialogue != null) act(dialogue);
        }

        // ── H 게이지 · 안내 ──────────────────────

        IEnumerator TrustDown()
        {
            var t = Txt("신뢰 ▼", 26, Red, Vector2.zero, new Vector2(240, 40), TextAlignmentOptions.Right);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = new Vector2(-64, -100);
            for (int i = 0; i < 3; i++)
            {
                yield return Fade(t, 0f, 1f, 0.2f);
                yield return Wait(0.35f);
                yield return Fade(t, 1f, 0.2f, 0.3f);
            }
            yield return FadeOut(0.4f, t);
        }

        IEnumerator RippleCalm()
        {
            var c = new Vector2(760, -140);
            var rings = new List<Image>();
            for (int i = 0; i < 3; i++) rings.Add(Img("fx_ring", new Color(Teal.r, Teal.g, Teal.b, 0f), c, new Vector2(160, 160)));
            for (float t = 0; t < 4.5f; t += Time.deltaTime)
            {
                for (int i = 0; i < rings.Count; i++)
                {
                    float p = Mathf.Repeat(t * (0.55f - t * 0.07f) + i / 3f, 1f); // 점점 느려진다
                    float s = 0.5f + p * 1.3f;
                    rings[i].rectTransform.localScale = new Vector3(s, s, 1);
                    Alpha(rings[i], (1 - p) * 0.5f * (1 - t / 4.5f));
                }
                yield return null;
            }
            yield return FadeOut(0.3f, rings.ToArray());
        }

        IEnumerator MoveTutorial()
        {
            string tip = Application.isMobilePlatform
                ? "화면을 누르면 다음 대사  ·  「기록」으로 지난 대사"
                : "클릭 · Space · Enter로 다음 대사  ·  휠을 올리거나 「기록」으로 지난 대사";
            var box = Img(null, new Color(Ink.r, Ink.g, Ink.b, 0f), new Vector2(0, -150), new Vector2(1000, 64));
            var t = Txt(tip, 24, new Color(Paper.r, Paper.g, Paper.b, 0f), Vector2.zero, new Vector2(980, 60), TextAlignmentOptions.Center, box.transform);
            for (float u = 0; u < 0.5f; u += Time.deltaTime)
            {
                Alpha(box, u / 0.5f * 0.85f);
                Alpha(t, u / 0.5f);
                yield return null;
            }
            yield return Wait(5.5f);
            yield return FadeOut(1f, box, t);
        }
    }
}

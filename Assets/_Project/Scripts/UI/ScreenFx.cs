using System.Collections;
using LastTranslator.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 배경, 장소 이름, 흰 화면 번쩍임, 장 제목 카드.
    /// 배경 그림은 Art/Backgrounds/bg_장면id.png (Tools/ArtGen/gen_backgrounds.py로 생성).
    /// 그림이 없는 장면은 표의 임시 색으로 칠한다.
    /// </summary>
    public sealed partial class ScreenFx : MonoBehaviour
    {
        [SerializeField] Image background;
        [SerializeField] TMP_Text locationLabel;
        [SerializeField] Image flash;
        [SerializeField] TMP_Text titleCard;
        [SerializeField] RectTransform shakeTarget; // 세기 4 진동 대상. 비우면 배경만 흔들림
        [SerializeField] Sprite[] backgrounds;      // 이름이 bg_장면id

        // # scene: 태그 → 장소 이름, 임시 배경색
        static readonly (string id, string name, string hex)[] Scenes =
        {
            ("black", "", "#000000"),
            ("lab", "해원의 연구실", "#1C1A17"),
            ("helicopter", "헬기 안", "#12202E"),
            ("helipad", "부표 기지 · 헬기장", "#16293B"),
            ("corridor", "부표 기지 · 복도", "#142434"),
            ("briefing_room", "부표 기지 · 회의실", "#1A2430"),
            ("briefing_room_3", "부표 기지 · 회의실", "#1A2430"), // 3장: 화면 속 바벨 신뢰도 41.7%
            ("briefing_room_4", "부표 기지 · 회의실", "#1A2430"), // 4장: 바벨 재가동 대기
            ("ward_7", "의료동 7호실", "#1D2A2E"),
            ("resonance_room", "공명실", "#0B1A2B"),
            ("quarters", "해원의 숙소", "#1B1E26"),
            ("quarters_night", "해원의 숙소 · 밤", "#0A0F18"),
            ("dream", "", "#06121F"),
            ("cafeteria", "부표 기지 · 식당", "#1E2329"),
            ("dohyun_office", "도현의 사무실", "#1A1F27"),
            ("resonance_room_live", "공명실 · 생중계", "#0B1A2B"),
            ("sea_hanla", "한라함 함교 영상", "#10202C"),
            ("deck", "부표 기지 · 갑판", "#0C1622"),
            ("control_room", "제어실", "#151C24"),
            ("quarters_bath", "해원의 숙소 · 욕실", "#1A1F26"),
            ("chorus_memory", "코러스의 기억", "#050C16"),
            ("memory_edge", "기억의 가장자리", "#03070D"),
            ("nursing_home", "바닷가 요양원", "#2A2F33"),
            ("sea_dusk", "바다 · 18시", "#1B1620"),
            ("chorus_harmony", "", "#071622"),
            ("white", "", "#E9EEF0"),
        };

        /// <summary>장면 id의 장소 이름 (세이브 슬롯 표시용). 모르면 빈 글자.</summary>
        public static string LocationName(string id)
        {
            foreach (var s in Scenes)
                if (s.id == id) return s.name;
            return "";
        }

        public void SetScene(string id)
        {
            ClearFx(); // 앞 장면의 연출은 장면과 함께 사라진다
            foreach (var s in Scenes)
            {
                if (s.id != id) continue;
                var sprite = FindBackground(id);
                background.sprite = sprite;
                if (sprite != null) background.color = Color.white;
                else
                {
                    ColorUtility.TryParseHtmlString(s.hex, out var c);
                    background.color = c;
                }
                locationLabel.text = "REC  ·  " + LastTranslator.Localization.Loc.T(s.name); // 기록 표지처럼
                return;
            }
            locationLabel.text = id;
            Debug.LogWarning($"[ScreenFx] 등록되지 않은 장면: {id}");
        }

        Sprite FindBackground(string id)
        {
            if (backgrounds == null) return null;
            string name = "bg_" + id;
            foreach (var b in backgrounds)
                if (b != null && b.name == name) return b;
            return null;
        }

        public void HandleFx(string id)
        {
            switch (id)
            {
                case "disconnect_white": StartCoroutine(Flash(Color.white, GameSettings.ReduceMotion ? 0.5f : 1.2f, GameSettings.ReduceMotion ? 0.35f : 1f)); break;
                case "connect_start": StartCoroutine(Flash(new Color(0.247f, 0.820f, 0.769f), 0.6f, GameSettings.ReduceMotion ? 0.35f : 1f)); break;
                case "intensity4_shake":
                case "intensity4_shake_private": StartCoroutine(Shake(0.8f, GameSettings.ReduceMotion ? 3f : 12f)); break;
                default:
                    if (!TryEffect(id)) Debug.Log($"[ScreenFx] 연출 (아직 없음): {id}");
                    break;
            }
        }

        public void ShowTitle(string text) => StartCoroutine(Title(text));

        IEnumerator Flash(Color color, float seconds, float peak = 1f)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                color.a = (1f - t / seconds) * peak;
                flash.color = color;
                yield return null;
            }
            color.a = 0;
            flash.color = color;
        }

        /// <summary>세기 4: 화면 전체가 미세하게 진동한다.</summary>
        IEnumerator Shake(float seconds, float strength)
        {
            var rt = shakeTarget != null ? shakeTarget : background.rectTransform;
            var origin = rt.anchoredPosition;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                rt.anchoredPosition = origin + Random.insideUnitCircle * strength * (1f - t / seconds);
                yield return null;
            }
            rt.anchoredPosition = origin;
        }

        IEnumerator Title(string text)
        {
            titleCard.text = text;
            for (float t = 0; t < 3f; t += Time.deltaTime)
            {
                float a = t < 0.8f ? t / 0.8f : t > 2.2f ? (3f - t) / 0.8f : 1f;
                titleCard.alpha = a;
                yield return null;
            }
            titleCard.alpha = 0;
        }
    }
}

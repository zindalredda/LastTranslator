using System;
using LastTranslator.Localization;
using System.Collections.Generic;
using LastTranslator.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 시작 화면의 엔딩 기록. 본 엔딩은 제목과 한 줄 요약, 처음 본 날을 보여 주고
    /// 아직 못 본 엔딩은 이름을 가린 채 짧은 실마리만 보여 준다.
    /// </summary>
    public sealed class EndingsView : MonoBehaviour
    {
        [SerializeField] TMP_Text heading;
        [SerializeField] Transform container;
        [SerializeField] RectTransform cardTemplate; // 자식 Label(TMP_Text)
        [SerializeField] Button backButton;

        sealed class Info
        {
            public string Id, Title, Summary, Clue;
            public string Hint; // 엔딩을 하나라도 본 뒤 못 본 엔딩에 더 붙이는 구체적인 실마리
        }

        static readonly Info[] Endings =
        {
            new Info { Id = "A", Title = "경계에 선 사람",
                Summary = "코러스는 아주 느리게 꺼져 가고, 해원은 하루 30분씩 경계에 앉는다. 다 알지 못해도, 곁에 있을 수는 있다.",
                Clue = "공명과 나, 어느 쪽도 놓지 않은 채 마지막 회담에 선다.",
                Hint = "공명도 5 이상, 그리고 자기를 잃지 않은 채 마지막 선택에 닿으면 이 길이 열린다." },
            new Info { Id = "B", Title = "공명",
                Summary = "해원은 '여기'가 되었다. 8호실 앞에서 지안이 이름을 불러도 대답이 없다.",
                Clue = "코러스에게 아주 깊이 닿는다. 돌아올 이름이 없을 만큼.",
                Hint = "공명도 12 이상. 혹은 자기가 무너졌을 때 아무도 해원의 이름을 불러 주지 않으면." },
            new Info { Id = "C", Title = "침묵",
                Summary = "녹음 번호 213. 마지막 화자. 그 말을 아는 사람은 이제 해원 하나다.",
                Clue = "어떤 말은 옮기지 않는 쪽을 고른다.",
                Hint = "번역을 세 번 거부하면 회담에서 밀려난다. 마지막 선택에서 침묵을 골라도 된다." },
            new Info { Id = "D", Title = "왜곡된 평화",
                Summary = "평화가 왔고 해원은 인류의 첫 번역가가 되었다. 그 평화가 무엇 위에 서 있는지는 해원만 안다.",
                Clue = "듣기 좋은 말로 옮긴 적이 있다면. 혹은 모두가 해원을 믿는다면.",
                Hint = "번역을 두 번 이상 바꿔 전했거나 신뢰가 7 이상이면 마지막 선택에 이 길이 생긴다." },
            new Info { Id = "E", Title = "새로운 말",
                Summary = "다르지만, 곁에 있음. 코러스가 처음으로 화음을 낸다.",
                Clue = "어느 쪽 말도 아닌, 아직 없는 말이 필요하다.",
                Hint = "아버지의 불빛, 세 번 깜빡임의 뜻, 비틀지 않은 번역, 그리고 공명과 나 사이의 균형. 위의 '지난 회차'를 보라." },
        };

        readonly List<GameObject> _spawned = new List<GameObject>();
        Action _onBack;

        public bool IsOpen => gameObject.activeSelf;

        void Awake()
        {
            cardTemplate.gameObject.SetActive(false);
            backButton.onClick.AddListener(Back);
        }

        public void Show(Action onBack)
        {
            _onBack = onBack;
            gameObject.SetActive(true);
            Rebuild();
        }

        public void Hide() => gameObject.SetActive(false);

        public void Back()
        {
            Hide();
            _onBack?.Invoke();
        }

        void Rebuild()
        {
            foreach (var go in _spawned) Destroy(go);
            _spawned.Clear();

            int seen = 0;
            bool replay = MetaProgress.IsReplay;
            var last = MetaProgress.LastRun;
            if (last != null && !MetaProgress.HasSeen("E"))
            {
                var lastCard = Instantiate(cardTemplate, container);
                lastCard.gameObject.SetActive(true);
                lastCard.GetComponentInChildren<TMP_Text>().text = LastRunText(last);
                SetHeight(lastCard, 250);
                _spawned.Add(lastCard.gameObject);
            }
            foreach (var e in Endings)
            {
                bool has = MetaProgress.HasSeen(e.Id);
                if (has) seen++;
                var card = Instantiate(cardTemplate, container);
                card.gameObject.SetActive(true);
                card.GetComponentInChildren<TMP_Text>().text = has ? Seen(e) : Unseen(e, replay);
                if (!has && replay) SetHeight(card, 170);
                var bg = card.GetComponent<Image>();
                if (bg != null && !has) bg.color = new Color(bg.color.r, bg.color.g, bg.color.b, bg.color.a * 0.5f);
                _spawned.Add(card.gameObject);
            }
            heading.text = Loc.T("엔딩 기록") + $"  <size=60%><color=#3FD1C4>{seen} / {Endings.Length}</color></size>";
        }

        static string Seen(Info e)
        {
            var at = MetaProgress.EndingSeenAt(e.Id);
            string date = at.HasValue ? "  <size=75%><color=#8A949E>" + Loc.F("처음 본 날 {0}", at.Value.ToString("yyyy.MM.dd")) + "</color></size>" : "";
            string mark = e.Id == "E" ? "  <size=75%><color=#E8C15A>진엔딩</color></size>" : "";
            return $"<b>{Loc.F("엔딩 {0}.", e.Id)} {Loc.T(e.Title)}</b>{mark}{date}\n<size=85%><color=#C9CED4>{Loc.T(e.Summary)}</color></size>";
        }

        static string Unseen(Info e, bool replay) =>
            $"<color=#8A949E><b>{Loc.F("엔딩 {0}.", e.Id)} ? ? ?</b></color>\n<size=85%><color=#6B757F>{Loc.T(e.Clue)}</color></size>" +
            (replay ? $"\n<size=78%><color=#3FD1C4>{Loc.T("실마리")}</color>  <color=#9AA3AB>{Loc.T(e.Hint)}</color></size>" : "");

        static void SetHeight(RectTransform card, float h)
        {
            var le = card.GetComponent<LayoutElement>();
            if (le != null) le.preferredHeight = h;
        }

        /// <summary>지난 회차가 엔딩 E(새로운 말)의 조건에 얼마나 닿았는지. 자아 숫자는 숨기고 됐는지만 보인다.</summary>
        static string LastRunText(MetaProgress.RunSummary r)
        {
            string Row(bool ok, string text) =>
                $"<color=#{(ok ? "3FD1C4" : "E0564B")}>{(ok ? "○" : "×")}</color>  <color=#{(ok ? "C9CED4" : "EDE6D6")}>{text}</color>";
            var sb = new System.Text.StringBuilder();
            sb.Append($"<b>{Loc.T("지난 회차")}</b>  <size=75%><color=#8A949E>{Loc.F("엔딩 {0}에 닿았다 · 엔딩 E까지", r.ending)}</color></size>\n<size=78%>");
            sb.Append(Row(r.resonance >= 8, Loc.F("코러스와 충분히 공명한다  (공명도 {0} / 8)", r.resonance))).Append("<space=2em>");
            sb.Append(Row(r.ego >= 10, "자기 이름을 잃지 않는다")).Append('\n');
            sb.Append(Row(r.trust >= 1, Loc.F("사람들의 신뢰를 조금이라도 남긴다  (신뢰 {0})", r.trust))).Append("<space=2em>");
            sb.Append(Row(r.distortion <= 1, Loc.F("번역을 바꿔 전한 건 한 번까지  ({0}번)", r.distortion))).Append('\n');
            sb.Append(Row(r.father >= 3, Loc.F("아버지의 불빛에 답한다  ({0} / 3)", r.father))).Append("<space=2em>");
            sb.Append(Row(r.heardThree, "세 번 깜빡임의 뜻을 듣는다"));
            sb.Append("</size>");
            return sb.ToString();
        }
    }
}

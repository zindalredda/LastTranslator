using System;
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
        }

        static readonly Info[] Endings =
        {
            new Info { Id = "A", Title = "경계에 선 사람",
                Summary = "코러스는 아주 느리게 꺼져 가고, 해원은 하루 30분씩 경계에 앉는다. 다 알지 못해도, 곁에 있을 수는 있다.",
                Clue = "공명과 나, 어느 쪽도 놓지 않은 채 마지막 회담에 선다." },
            new Info { Id = "B", Title = "공명",
                Summary = "해원은 '여기'가 되었다. 8호실 앞에서 지안이 이름을 불러도 대답이 없다.",
                Clue = "코러스에게 아주 깊이 닿는다. 돌아올 이름이 없을 만큼." },
            new Info { Id = "C", Title = "침묵",
                Summary = "녹음 번호 213. 마지막 화자. 그 말을 아는 사람은 이제 해원 하나다.",
                Clue = "어떤 말은 옮기지 않는 쪽을 고른다." },
            new Info { Id = "D", Title = "왜곡된 평화",
                Summary = "평화가 왔고 해원은 인류의 첫 번역가가 되었다. 그 평화가 무엇 위에 서 있는지는 해원만 안다.",
                Clue = "듣기 좋은 말로 옮긴 적이 있다면. 혹은 모두가 해원을 믿는다면." },
            new Info { Id = "E", Title = "새로운 말",
                Summary = "다르지만, 곁에 있음. 코러스가 처음으로 화음을 낸다.",
                Clue = "어느 쪽 말도 아닌, 아직 없는 말이 필요하다." },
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
            foreach (var e in Endings)
            {
                bool has = MetaProgress.HasSeen(e.Id);
                if (has) seen++;
                var card = Instantiate(cardTemplate, container);
                card.gameObject.SetActive(true);
                card.GetComponentInChildren<TMP_Text>().text = has ? Seen(e) : Unseen(e);
                var bg = card.GetComponent<Image>();
                if (bg != null && !has) bg.color = new Color(bg.color.r, bg.color.g, bg.color.b, bg.color.a * 0.5f);
                _spawned.Add(card.gameObject);
            }
            heading.text = $"엔딩 기록  <size=60%><color=#3FD1C4>{seen} / {Endings.Length}</color></size>";
        }

        static string Seen(Info e)
        {
            var at = MetaProgress.EndingSeenAt(e.Id);
            string date = at.HasValue ? $"  <size=75%><color=#8A949E>처음 본 날 {at.Value:yyyy.MM.dd}</color></size>" : "";
            string mark = e.Id == "E" ? "  <size=75%><color=#E8C15A>진엔딩</color></size>" : "";
            return $"<b>엔딩 {e.Id}. {e.Title}</b>{mark}{date}\n<size=85%><color=#C9CED4>{e.Summary}</color></size>";
        }

        static string Unseen(Info e) =>
            $"<color=#8A949E><b>엔딩 {e.Id}. ? ? ?</b></color>\n<size=85%><color=#6B757F>{e.Clue}</color></size>";
    }
}

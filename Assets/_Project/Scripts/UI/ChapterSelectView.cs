using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LastTranslator.Localization;
using LastTranslator.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 장 선택 · 갈림길 흐름도 (Figma "10 장 선택 · 갈림길 흐름도 초안").
    /// 왼쪽: 장 카드. 닿은 장은 가장 최근 회차가 그 장에 들어선 순간의 공명도·신뢰를 보여 준다.
    /// 오른쪽: 고른 장에서 지나온 갈림길. 고른 길은 밝게, 아직 안 고른 길은 흐리게, 그 길 뒤에 본 엔딩은 금색 글자로.
    /// 아래 버튼으로 그 장 첫머리부터 새 회차를 시작한다 (MetaProgress.ChapterStart).
    /// </summary>
    public sealed class ChapterSelectView : MonoBehaviour
    {
        [SerializeField] TMP_Text heading;
        [SerializeField] Transform chapterContainer;
        [SerializeField] Button chapterTemplate;    // 자식 Label(TMP_Text)
        [SerializeField] TMP_Text detailTitle;
        [SerializeField] TMP_Text detailStart;      // 이 장을 시작할 때의 값
        [SerializeField] Transform flowContainer;
        [SerializeField] TMP_Text nodeTemplate;     // 갈림길 하나
        [SerializeField] ScrollRect flowScroll;
        [SerializeField] Button startButton;
        [SerializeField] Button backButton;

        public const int ChapterCount = 5;

        static readonly string[] Names = { "첫 울림", "첫 협상", "균열", "공명", "마지막 번역" };

        const string Teal = "3FD1C4", Gold = "E8C15A", Paper = "EDE6D6", Gray = "8A949E", Dim = "6B757F";

        readonly List<GameObject> _cards = new List<GameObject>();
        readonly List<GameObject> _nodes = new List<GameObject>();
        Action _onBack;
        Action<int> _onStart;
        int _selected = 1;

        public bool IsOpen => gameObject.activeSelf;

        void Awake()
        {
            chapterTemplate.gameObject.SetActive(false);
            nodeTemplate.gameObject.SetActive(false);
            backButton.onClick.AddListener(Back);
            startButton.onClick.AddListener(() =>
            {
                if (Reached(_selected)) _onStart?.Invoke(_selected);
            });
        }

        /// <summary>onStart는 고른 장 번호를 받아 새 회차를 시작한다.</summary>
        public void Show(Action onBack, Action<int> onStart)
        {
            _onBack = onBack;
            _onStart = onStart;
            gameObject.SetActive(true);
            _selected = 1;
            for (int c = ChapterCount; c >= 1; c--)
                if (Reached(c)) { _selected = c; break; }
            Rebuild();
        }

        public void Hide() => gameObject.SetActive(false);

        public void Back()
        {
            Hide();
            _onBack?.Invoke();
        }

        /// <summary>그 장에 닿은 적이 있는가. 1장은 언제나 시작할 수 있다.</summary>
        static bool Reached(int chapter) => chapter == 1 || MetaProgress.ChapterStartOf(chapter) != null;

        static string NameOf(int chapter) => Loc.T(Names[Mathf.Clamp(chapter - 1, 0, Names.Length - 1)]);

        void Rebuild()
        {
            foreach (var go in _cards) Destroy(go);
            _cards.Clear();

            int nodes = 0, taken = 0;
            foreach (var b in MetaProgress.Branches)
            {
                nodes++;
                taken += b.options.Count(o => o.taken);
            }
            heading.text = Loc.T("장 선택") + "  <size=55%><color=#" + Teal + ">" +
                           Loc.F("지나온 갈림길 {0} · 고른 길 {1}", nodes, taken) + "</color></size>";

            for (int c = 1; c <= ChapterCount; c++)
            {
                int chapter = c;
                var card = Instantiate(chapterTemplate, chapterContainer);
                card.gameObject.SetActive(true);
                var label = card.GetComponentInChildren<TMP_Text>();
                label.richText = true;
                label.text = CardText(chapter, chapter == _selected);
                card.interactable = Reached(chapter);
                card.onClick.AddListener(() =>
                {
                    _selected = chapter;
                    Rebuild();
                });
                _cards.Add(card.gameObject);
            }
            ShowDetail(_selected);
        }

        static string CardText(int chapter, bool selected)
        {
            string num = Loc.F("{0}장", chapter);
            if (!Reached(chapter))
                return $"<size=72%><color=#{Dim}>{num}</color></size>\n<color=#{Dim}>? ? ?</color>\n<size=60%><color=#{Dim}>{Loc.T("아직 닿지 않았다")}</color></size>";
            var list = MetaProgress.BranchesOf(chapter).ToList();
            int taken = list.Sum(b => b.options.Count(o => o.taken));
            var start = MetaProgress.ChapterStartOf(chapter);
            string gauges = chapter > 1 && start != null ? $"   <color=#{Gray}>{Loc.F("공명도 {0} · 신뢰 {1}", start.resonance, start.trust)}</color>" : "";
            string title = selected ? $"<color=#{Teal}>{NameOf(chapter)}</color>" : NameOf(chapter);
            return $"<size=72%><color=#{Teal}>{num}</color>{gauges}</size>\n{title}\n" +
                   $"<size=60%><color=#{Gray}>{Loc.F("갈림길 {0} · 고른 길 {1}", list.Count, taken)}</color></size>";
        }

        void ShowDetail(int chapter)
        {
            foreach (var go in _nodes) Destroy(go);
            _nodes.Clear();

            detailTitle.text = Loc.F("{0}장.", chapter) + " " + NameOf(chapter);
            var start = MetaProgress.ChapterStartOf(chapter);
            if (chapter == 1) detailStart.text = Loc.T("처음부터. 모든 값이 0에서 시작한다.");
            else if (start != null)
                detailStart.text = Loc.F("이 장을 시작할 때  공명도 {0} · 신뢰 {1}", start.resonance, start.trust) +
                                   $"   <color=#{Dim}>({Loc.F("{0} 회차", new DateTime(start.ticks).ToString("yyyy.MM.dd"))})</color>";
            else detailStart.text = Loc.T("아직 닿지 않았다");

            var list = MetaProgress.BranchesOf(chapter).ToList();
            if (list.Count == 0)
                AddNode($"<color=#{Dim}>{Loc.T("아직 지나온 갈림길이 없다.")}</color>");
            foreach (var b in list) AddNode(NodeText(b));

            var label = startButton.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = chapter == 1 ? Loc.T("처음부터 시작") : Loc.F("{0}장부터 다시 시작", chapter);
            startButton.interactable = Reached(chapter);
            if (flowScroll != null) flowScroll.verticalNormalizedPosition = 1f;
        }

        void AddNode(string text)
        {
            var node = Instantiate(nodeTemplate, flowContainer);
            node.gameObject.SetActive(true);
            node.richText = true;
            node.text = text;
            _nodes.Add(node.gameObject);
        }

        static string NodeText(MetaProgress.BranchNode b)
        {
            var sb = new StringBuilder();
            string prompt = Short(Loc.T(b.prompt ?? "").Trim(), Loc.English ? 90 : 48);
            if (prompt.Length == 0) prompt = Loc.T("갈림길");
            sb.Append($"<size=70%><color=#{Teal}>▶</color></size>  <size=85%><color=#{Gray}>{Escape(prompt)}</color></size>");
            foreach (var o in b.options)
            {
                string text = Escape(Loc.T(o.text ?? ""));
                sb.Append("\n<indent=1.6em>");
                if (o.taken)
                {
                    sb.Append($"<color=#{Teal}>●</color>  <color=#{Paper}>{text}</color>");
                    if (!string.IsNullOrEmpty(o.endings))
                    {
                        sb.Append($"  <size=80%><color=#{Gold}>");
                        foreach (char e in o.endings) sb.Append($" [{e}]");
                        sb.Append("</color></size>");
                    }
                }
                else sb.Append($"<color=#{Dim}>○  {text}</color>");
                sb.Append("</indent>");
            }
            return sb.ToString();
        }

        static string Short(string s, int max)
        {
            s = s.Replace('\n', ' ');
            return s.Length <= max ? s : s.Substring(0, max - 1).TrimEnd() + "…";
        }

        /// <summary>대사 속 꺾쇠가 서식 태그로 읽히지 않게.</summary>
        static string Escape(string s) => s.Replace("<", "<noparse><</noparse>");
    }
}

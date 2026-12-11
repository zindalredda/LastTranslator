using System;
using System.Collections.Generic;
using LastTranslator.Story;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 설정 자료집. 엔딩 다섯 개를 모두 본 뒤 시작 화면에서 열린다.
    /// 왼쪽 목록에서 항목을 고르면 오른쪽에 글이 뜬다. 글이 길면 휠·드래그로 내린다.
    /// 위·아래 화살표로 항목을 옮길 수 있다. 글은 Story.Archive에 있다.
    /// </summary>
    public sealed class ArchiveView : MonoBehaviour
    {
        [SerializeField] TMP_Text heading;
        [SerializeField] Transform tabContainer;
        [SerializeField] Button tabTemplate;     // 자식 Label(TMP_Text)
        [SerializeField] ScrollRect scroll;
        [SerializeField] TMP_Text body;          // scroll.content
        [SerializeField] Button backButton;

        static readonly Color Selected = new Color(0.247f, 0.82f, 0.769f);   // #3FD1C4
        static readonly Color Normal = new Color(0.929f, 0.902f, 0.839f);   // #EDE6D6

        readonly List<Button> _tabs = new List<Button>();
        int _current;
        Action _onBack;
        IReadOnlyList<Archive.Section> _sections = Archive.Sections;
        IReadOnlyList<Archive.Section> _built;

        public bool IsOpen => gameObject.activeSelf;

        void Awake()
        {
            tabTemplate.gameObject.SetActive(false);
            backButton.onClick.AddListener(Back);
        }

        public void Show(Action onBack) =>
            Show(onBack, Archive.Sections, "설정 자료집  <size=60%><color=#E8C15A>모든 엔딩을 본 사람에게</color></size>");

        /// <summary>같은 화면으로 다른 글 묶음(만든 이와 라이선스 등)을 연다.</summary>
        public void Show(Action onBack, IReadOnlyList<Archive.Section> sections, string title)
        {
            _onBack = onBack;
            gameObject.SetActive(true);
            if (_built != sections)
            {
                _sections = sections;
                BuildTabs();
                _current = 0;
            }
            heading.text = title;
            Select(_current);
        }

        public void Hide() => gameObject.SetActive(false);

        public void Back()
        {
            Hide();
            _onBack?.Invoke();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.downArrowKey.wasPressedThisFrame) Select(Mathf.Min(_current + 1, _sections.Count - 1));
            else if (kb.upArrowKey.wasPressedThisFrame) Select(Mathf.Max(_current - 1, 0));
        }

        void BuildTabs()
        {
            foreach (var t in _tabs) Destroy(t.gameObject);
            _tabs.Clear();
            _built = _sections;
            for (int i = 0; i < _sections.Count; i++)
            {
                var b = Instantiate(tabTemplate, tabContainer);
                b.gameObject.SetActive(true);
                b.GetComponentInChildren<TMP_Text>().text = _sections[i].Title;
                int index = i;
                b.onClick.AddListener(() => Select(index));
                _tabs.Add(b);
            }
        }

        void Select(int index)
        {
            _current = index;
            var s = _sections[index];
            body.text = $"<size=125%><b>{s.Title}</b></size>\n\n{s.Body}";
            for (int i = 0; i < _tabs.Count; i++)
            {
                var label = _tabs[i].GetComponentInChildren<TMP_Text>();
                label.color = i == index ? Selected : Normal;
                label.fontStyle = i == index ? FontStyles.Bold : FontStyles.Normal;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(body.rectTransform);
            scroll.verticalNormalizedPosition = 1f;
        }
    }
}

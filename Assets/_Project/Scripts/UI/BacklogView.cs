using System;
using System.Text;
using LastTranslator.Story;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 대사 기록 화면. 일시정지 메뉴의 "대사 기록"이나, 이야기 중에 휠을 위로 굴려 연다.
    /// 맨 아래(가장 최근)부터 보이고, 휠·드래그로 거슬러 올라간다. 아래 끝에서 휠을 더 내리면 닫힌다.
    /// </summary>
    public sealed class BacklogView : MonoBehaviour
    {
        [SerializeField] ScrollRect scroll;
        [SerializeField] TMP_Text body;   // scroll.content
        [SerializeField] Button backButton;

        Action _onBack;
        float _openedAt;

        public bool IsOpen => gameObject.activeSelf;

        void Awake() => backButton.onClick.AddListener(Back);

        public void Show(Action onBack)
        {
            _onBack = onBack;
            gameObject.SetActive(true);
            _openedAt = Time.unscaledTime;
            body.text = Build();
            LayoutRebuilder.ForceRebuildLayoutImmediate(body.rectTransform);
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 0f; // 가장 최근 줄
        }

        public void Hide() => gameObject.SetActive(false);

        public void Back()
        {
            Hide();
            _onBack?.Invoke();
        }

        void Update()
        {
            // 맨 아래에서 휠을 더 내리면 이야기로 돌아간다 (연 직후의 관성은 무시)
            var mouse = Mouse.current;
            if (mouse == null || Time.unscaledTime - _openedAt < 0.4f) return;
            if (mouse.scroll.ReadValue().y < 0f && scroll.verticalNormalizedPosition <= 0.001f) Back();
        }

        static string Build()
        {
            var entries = Backlog.Entries;
            if (entries.Count == 0) return "<color=#8A949E>아직 기록된 말이 없다.</color>";
            var sb = new StringBuilder();
            foreach (var e in entries)
            {
                if (sb.Length > 0) sb.Append("\n\n");
                if (e.Choice)
                    sb.Append("<color=#3FD1C4>▶ ").Append(Escape(e.Text)).Append("</color>");
                else if (string.IsNullOrEmpty(e.Speaker))
                    sb.Append("<color=#8A949E>").Append(Escape(e.Text)).Append("</color>");
                else
                    sb.Append("<b><color=#EDE6D6>").Append(Escape(e.Speaker)).Append("</color></b>\n").Append(Escape(e.Text));
            }
            return sb.ToString();
        }

        // 대사 안의 < >가 서식으로 읽히지 않게
        static string Escape(string s) => s.Replace("<", "<noparse><</noparse>");
    }
}

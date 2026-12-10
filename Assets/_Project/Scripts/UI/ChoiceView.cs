using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>선택지 목록. template 버튼을 복제해 쓴다. 제한 시간이 있으면 timerText에 남은 초를 보여 준다.</summary>
    public sealed class ChoiceView : MonoBehaviour
    {
        [SerializeField] Transform container;
        [SerializeField] Button template;
        [SerializeField] TMP_Text timerText; // 선택

        readonly List<Button> _spawned = new List<Button>();

        public bool IsOpen => gameObject.activeSelf;

        void Awake() => template.gameObject.SetActive(false);

        public void SetTimer(int? secondsLeft)
        {
            if (timerText == null) return;
            timerText.gameObject.SetActive(secondsLeft.HasValue);
            if (secondsLeft.HasValue) timerText.text = secondsLeft.Value.ToString();
            if (secondsLeft.HasValue && secondsLeft.Value > 0 && secondsLeft.Value <= 5)
                Sound.AudioDirector.Play("timer_tick", 0.6f);
        }

        public void Show(IReadOnlyList<string> texts, Action<int> onChoose)
        {
            Clear();
            SetTimer(null);
            gameObject.SetActive(true);
            for (int i = 0; i < texts.Count; i++)
            {
                int index = i;
                var button = Instantiate(template, container);
                button.gameObject.SetActive(true);
                var label = button.transform.Find("Label")?.GetComponent<TMP_Text>() ?? button.GetComponentInChildren<TMP_Text>();
                label.text = texts[i];
                var number = button.transform.Find("Index")?.GetComponent<TMP_Text>();
                if (number != null) number.text = (i + 1).ToString("00");
                FitHeight(button, label);
                button.onClick.AddListener(() =>
                {
                    Hide();
                    onChoose(index);
                });
                _spawned.Add(button);
            }
        }

        const float VerticalPadding = 28f;

        /// <summary>글이 길어 여러 줄이 되면 그만큼 버튼을 키운다. 템플릿 높이보다 낮아지지는 않는다.</summary>
        void FitHeight(Button button, TMP_Text label)
        {
            var element = button.GetComponent<LayoutElement>();
            if (element == null) return;
            float baseHeight = template.GetComponent<LayoutElement>().preferredHeight;
            float width = ((RectTransform)container).rect.width + label.rectTransform.sizeDelta.x;
            label.text = LineBreaker.Break(label, label.text, width);
            float textHeight = label.GetPreferredValues(label.text, Mathf.Max(1f, width), 0f).y;
            element.preferredHeight = Mathf.Max(baseHeight, Mathf.Ceil(textHeight + VerticalPadding));
        }

        public void Hide()
        {
            Clear();
            SetTimer(null);
            gameObject.SetActive(false);
        }

        void Clear()
        {
            foreach (var b in _spawned) Destroy(b.gameObject);
            _spawned.Clear();
        }
    }
}

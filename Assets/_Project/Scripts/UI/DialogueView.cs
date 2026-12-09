using System.Collections;
using LastTranslator.Save;
using TMPro;
using UnityEngine;

namespace LastTranslator.UI
{
    /// <summary>
    /// 대사 창. 화자가 없으면 지문으로 보고 이름표를 숨기고 흐린 색으로 쓴다.
    /// 글자는 한 자씩 나오며(타자기), 진행 입력이 들어오면 바로 다 보여 준다.
    /// </summary>
    public sealed class DialogueView : MonoBehaviour
    {
        [SerializeField] GameObject speakerPanel;
        [SerializeField] TMP_Text speakerText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] GameObject continueIndicator;
        [SerializeField] float charsPerSecond = 45f;
        [SerializeField] Color lineColor = new Color(0.949f, 0.937f, 0.910f);      // 종이 흰색 #F2EFE8
        [SerializeField] Color narrationColor = new Color(0.541f, 0.580f, 0.620f); // 기지 회색 #8A949E

        Coroutine _typing;
        public bool IsTyping => _typing != null;
        /// <summary>마지막 글자까지 다 나온 시각 (자동 진행용). 타이핑 중이면 -1.</summary>
        public float ShownCompletelyAt { get; private set; } = -1f;
        public int Length => bodyText.text?.Length ?? 0;

        public void Show(string speaker, string text)
        {
            bool narration = string.IsNullOrEmpty(speaker);
            speakerPanel.SetActive(!narration);
            speakerText.text = speaker;
            FitSpeakerPanel(narration);
            bodyText.text = text;
            bodyText.color = narration ? narrationColor : lineColor;
            bodyText.fontStyle = narration ? FontStyles.Italic : FontStyles.Normal;

            if (_typing != null) StopCoroutine(_typing);
            _typing = null;
            ShownCompletelyAt = -1f;
            charsPerSecond = GameSettings.CharsPerSecond;
            if (charsPerSecond <= 0f)
            {
                bodyText.maxVisibleCharacters = int.MaxValue;
                continueIndicator.SetActive(true);
                ShownCompletelyAt = Time.unscaledTime;
                return;
            }
            _typing = StartCoroutine(Type());
        }

        float _speakerMinWidth = -1f;

        /// <summary>이름표가 길면(처음 나온 인물의 역할 소개) 판을 넓힌다. 짧으면 원래 너비.</summary>
        void FitSpeakerPanel(bool narration)
        {
            if (narration || !(speakerPanel.transform is RectTransform rt)) return;
            if (_speakerMinWidth < 0f) _speakerMinWidth = rt.sizeDelta.x;
            var textRt = speakerText.rectTransform;
            float padding = -textRt.offsetMax.x + textRt.offsetMin.x; // 양옆 여백
            float need = speakerText.GetPreferredValues(speakerText.text).x + padding + 8f;
            rt.sizeDelta = new Vector2(Mathf.Max(_speakerMinWidth, need), rt.sizeDelta.y);
        }

        public void CompleteTyping()
        {
            if (_typing == null) return;
            StopCoroutine(_typing);
            _typing = null;
            bodyText.maxVisibleCharacters = int.MaxValue;
            continueIndicator.SetActive(true);
            ShownCompletelyAt = Time.unscaledTime;
        }

        IEnumerator Type()
        {
            continueIndicator.SetActive(false);
            bodyText.ForceMeshUpdate();
            int total = bodyText.textInfo.characterCount;
            float shown = 0f;
            bodyText.maxVisibleCharacters = 0;
            while (bodyText.maxVisibleCharacters < total)
            {
                shown += Time.deltaTime * charsPerSecond;
                bodyText.maxVisibleCharacters = Mathf.Min(total, (int)shown);
                yield return null;
            }
            _typing = null;
            continueIndicator.SetActive(true);
            ShownCompletelyAt = Time.unscaledTime;
        }
    }
}

using System.Collections;
using LastTranslator.Save;
using TMPro;
using UnityEngine;

namespace LastTranslator.UI
{
    /// <summary>
    /// 대사 창. 화자가 없으면 지문으로 보고 이름표를 숨기고 흐린 색 명조로 쓴다.
    /// 글자는 한 자씩 나오며(타자기), 진행 입력이 들어오면 바로 다 보여 준다.
    /// </summary>
    public sealed class DialogueView : MonoBehaviour
    {
        [SerializeField] GameObject speakerPanel;
        [SerializeField] TMP_Text speakerText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] GameObject continueIndicator;
        [SerializeField] float charsPerSecond = 45f;
        [SerializeField] Color lineColor = new Color(0.929f, 0.902f, 0.839f);      // 종이색 #EDE6D6
        [SerializeField] Color narrationColor = new Color(0.541f, 0.580f, 0.620f); // 기지 회색 #8A949E
        [SerializeField] PortraitView portrait; // 선택. 지문이면 감춘다
        [SerializeField] TMP_FontAsset narrationFont; // 지문은 해원의 기록처럼 명조로 (없으면 대사와 같은 글꼴에 기울임)

        TMP_FontAsset _lineFont;

        Coroutine _typing;
        public bool IsTyping => _typing != null;
        /// <summary>마지막 글자까지 다 나온 시각 (자동 진행용). 타이핑 중이면 -1.</summary>
        public float ShownCompletelyAt { get; private set; } = -1f;
        public int Length => bodyText.text?.Length ?? 0;

        int _lineNo; // 연출이 끝나기 전에 다음 줄로 넘어갔는지

        public void Show(string speaker, string text)
        {
            _lineNo++;
            bool narration = string.IsNullOrEmpty(speaker);
            if (narration && portrait != null) portrait.Hide();
            speakerPanel.SetActive(!narration);
            speakerText.text = speaker;
            FitSpeakerPanel(narration);
            bodyText.text = text;
            bodyText.color = narration ? narrationColor : lineColor;
            if (_lineFont == null) _lineFont = bodyText.font;
            bool serif = narration && narrationFont != null;
            bodyText.font = serif ? narrationFont : _lineFont;
            bodyText.fontStyle = narration && !serif ? FontStyles.Italic : FontStyles.Normal;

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

        /// <summary>대사 줄의 초상. Show 다음에 부른다. id가 비면 감춘다.</summary>
        public void ShowPortrait(string id)
        {
            if (portrait != null) portrait.Show(id);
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

        /// <summary># fx: nameplate_flicker_*: 이름표가 잠깐 끊겼다 돌아온다.</summary>
        public void FlickerName(int times) => StartCoroutine(Flicker(times));

        IEnumerator Flicker(int times)
        {
            for (int i = 0; i < times; i++)
            {
                speakerText.alpha = 0.12f;
                yield return new WaitForSeconds(0.09f);
                speakerText.alpha = 1f;
                yield return new WaitForSeconds(0.16f);
            }
        }

        /// <summary># fx: text_sharpen: 글자가 한순간 유난히 또렷해진다.</summary>
        public void Sharpen() => StartCoroutine(SharpenRun());

        IEnumerator SharpenRun()
        {
            int line = _lineNo;
            var color = bodyText.color;
            var style = bodyText.fontStyle;
            bodyText.color = Color.white;
            bodyText.fontStyle = style | FontStyles.Bold;
            yield return new WaitForSeconds(0.5f);
            for (float t = 0; t < 0.8f && line == _lineNo; t += Time.deltaTime)
            {
                bodyText.color = Color.Lerp(Color.white, color, t / 0.8f);
                yield return null;
            }
            if (line != _lineNo) yield break;
            bodyText.color = color;
            bodyText.fontStyle = style;
        }

        /// <summary># fx: underline_untranslatable: 옮길 수 없는 낱말에 빨간 밑줄.</summary>
        public void Underline(string word)
        {
            if (string.IsNullOrEmpty(word) || bodyText.text == null || !bodyText.text.Contains(word)) return;
            bodyText.text = bodyText.text.Replace(word, "<u><color=#E0564B>" + word + "</color></u>");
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

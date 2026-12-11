using LastTranslator.Save;
using TMPro;
using UnityEngine;

namespace LastTranslator.UI
{
    /// <summary>
    /// 설정의 "글자 크기"를 이 글자에 적용한다. 기준 크기(baseSize)에 배율을 곱해 넣는다.
    /// 다른 코드가 크기를 바꿀 때는 text.fontSize 대신 TextScale.Set을 쓴다 (CompactLayout).
    /// shrinkToFit을 켜면 상자를 넘칠 때 기준 크기의 80%까지 저절로 줄인다 (대사 상자).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class TextScale : MonoBehaviour
    {
        [SerializeField] float baseSize;
        public bool shrinkToFit;

        TMP_Text _text;

        TMP_Text Text => _text != null ? _text : _text = GetComponent<TMP_Text>();

        void OnEnable()
        {
            GameSettings.Changed += Apply;
            Apply();
        }

        void OnDisable() => GameSettings.Changed -= Apply;

        public void Apply()
        {
            var t = Text;
            if (t == null) return;
            if (baseSize <= 0f) baseSize = t.fontSize;
            float size = baseSize * GameSettings.TextScale;
            if (shrinkToFit)
            {
                t.enableAutoSizing = true;
                t.fontSizeMax = size;
                t.fontSizeMin = Mathf.Min(baseSize, size) * 0.8f;
            }
            t.fontSize = size;
        }

        /// <summary>배율을 뺀 기준 크기.</summary>
        public static float BaseOf(TMP_Text t)
        {
            var s = t.GetComponent<TextScale>();
            if (s == null) return t.fontSize;
            if (s.baseSize <= 0f) s.baseSize = t.fontSize;
            return s.baseSize;
        }

        /// <summary>기준 크기를 바꾸고 배율을 곱해 넣는다. TextScale이 없으면 그냥 넣는다.</summary>
        public static void Set(TMP_Text t, float size)
        {
            var s = t.GetComponent<TextScale>();
            if (s == null) { t.fontSize = size; return; }
            s.baseSize = size;
            s.Apply();
        }
    }
}

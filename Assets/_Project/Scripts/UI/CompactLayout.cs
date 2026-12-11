using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 작은 화면(폰 가로)에서 쓸 자리와 크기. 장면 빌더(GameSceneBuilder)가 붙이고, UiScale이 켜고 끈다.
    /// 처음 Apply할 때 원래 값을 기억해 두었다가 큰 화면으로 돌아가면 되돌린다.
    /// 값이 0(또는 moveRect 꺼짐)인 항목은 건드리지 않는다.
    /// </summary>
    public sealed class CompactLayout : MonoBehaviour
    {
        [Header("자리 (moveRect를 켜야 바뀐다)")]
        public bool moveRect;
        public Vector2 anchorMin, anchorMax, pivot = new Vector2(0.5f, 0.5f), anchoredPosition, sizeDelta;

        [Header("0이면 그대로")]
        public float fontSize;          // 같은 오브젝트의 TMP 글자
        public float preferredHeight;   // 같은 오브젝트의 LayoutElement (버튼·줄 높이)
        public float spacing = -1f;     // 같은 오브젝트의 VerticalLayoutGroup (-1이면 그대로)
        public int gridColumns;         // 같은 오브젝트의 GridLayoutGroup
        public float alpha = -1f;       // 같은 오브젝트의 Image 불투명도 (-1이면 그대로)

        [Header("통째로 줄여 넣기")]
        [Tooltip("켜면 작은 화면에서 (캔버스 크기 - fitReserve) 안에 들어가도록 통째로 줄인다. 안쪽 배치가 고정된 판(퍼즐, 도감 설명)에 쓴다.")]
        public bool fit;
        public Vector2 fitReserve;
        [Tooltip("켜면 UiScale 배율만큼 키운다 (fit이 켜져 있으면 화면에 들어가는 만큼까지).")]
        public bool zoom;

        bool _saved;
        Vector2 _aMin, _aMax, _pivot, _pos, _size;
        float _font, _pref, _spacing, _alpha;
        int _cols;
        Vector3 _scale;

        public void Apply(bool compact, Vector2 canvasSize, float zoomFactor = 1f)
        {
            var rt = (RectTransform)transform;
            var text = GetComponent<TMP_Text>();
            var le = GetComponent<LayoutElement>();
            var vlg = GetComponent<VerticalLayoutGroup>();
            var grid = GetComponent<GridLayoutGroup>();
            var image = GetComponent<Image>();

            if (!_saved)
            {
                _saved = true;
                _aMin = rt.anchorMin;
                _aMax = rt.anchorMax;
                _pivot = rt.pivot;
                _pos = rt.anchoredPosition;
                _size = rt.sizeDelta;
                _scale = rt.localScale;
                if (text != null) _font = TextScale.BaseOf(text);
                if (le != null) _pref = le.preferredHeight;
                if (vlg != null) _spacing = vlg.spacing;
                if (grid != null) _cols = grid.constraintCount;
                if (image != null) _alpha = image.color.a;
            }

            if (!compact)
            {
                rt.anchorMin = _aMin;
                rt.anchorMax = _aMax;
                rt.pivot = _pivot;
                rt.anchoredPosition = _pos;
                rt.sizeDelta = _size;
                rt.localScale = _scale;
                if (text != null) TextScale.Set(text, _font);
                if (le != null) le.preferredHeight = _pref;
                if (vlg != null) vlg.spacing = _spacing;
                if (grid != null) grid.constraintCount = _cols;
                if (image != null) SetAlpha(image, _alpha);
                return;
            }

            if (moveRect)
            {
                rt.anchorMin = anchorMin;
                rt.anchorMax = anchorMax;
                rt.pivot = pivot;
                rt.anchoredPosition = anchoredPosition;
                rt.sizeDelta = sizeDelta;
            }
            if (fontSize > 0f && text != null) TextScale.Set(text, fontSize);
            if (preferredHeight > 0f && le != null) le.preferredHeight = preferredHeight;
            if (spacing >= 0f && vlg != null) vlg.spacing = spacing;
            if (gridColumns > 0 && grid != null) grid.constraintCount = gridColumns;
            if (alpha >= 0f && image != null) SetAlpha(image, alpha);

            if (fit || zoom)
            {
                // 고정 크기 판만 (앵커가 한 점일 때 sizeDelta가 곧 크기)
                var size = rt.sizeDelta;
                float s = zoom ? Mathf.Max(1f, zoomFactor) : 1f;
                if (fit)
                {
                    if (size.x > 0f) s = Mathf.Min(s, (canvasSize.x - fitReserve.x) / size.x);
                    if (size.y > 0f) s = Mathf.Min(s, (canvasSize.y - fitReserve.y) / size.y);
                }
                rt.localScale = _scale * Mathf.Max(0.4f, s);
            }
            else rt.localScale = _scale;
        }

        static void SetAlpha(Image image, float a)
        {
            var c = image.color;
            c.a = a;
            image.color = c;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;
using LastTranslator.Save;

namespace LastTranslator.UI
{
    /// <summary>
    /// 대사 창 왼쪽 위로 올라오는 인물 초상 (Tools/ArtGen/gen_portraits.py, Art/Characters/portrait_&lt;id&gt;.png).
    /// 화자가 바뀌면 잠깐 흐려졌다가 새 초상으로 떠오른다. 지문·일기·뉴스처럼 초상이 없는 줄에서는 사라진다.
    /// </summary>
    public sealed class PortraitView : MonoBehaviour
    {
        [SerializeField] Image image;
        [SerializeField] Sprite[] portraits;
        [SerializeField] float fadeSeconds = 0.18f;

        string _current;
        Sprite _target;
        float _alpha;      // 지금 보이는 정도 0~1
        bool _swapping;    // 다른 초상으로 바꾸는 중 (먼저 0까지 내려간다)

        void Awake()
        {
            if (image == null) image = GetComponent<Image>();
            image.raycastTarget = false;
            SetAlpha(0f);
        }

        /// <summary>id가 비었거나 그림이 없으면 감춘다.</summary>
        public void Show(string id)
        {
            Sprite s = Find(id);
            if (s == null) { Hide(); return; }
            if (id == _current && !_swapping) { _target = s; return; }
            _current = id;
            _target = s;
            if (_alpha <= 0.01f || GameSettings.ReduceMotion)
            {
                image.sprite = s;
                _swapping = false;
                if (GameSettings.ReduceMotion) SetAlpha(1f);
            }
            else _swapping = true;
        }

        public void Hide()
        {
            _current = null;
            _target = null;
            _swapping = false;
            if (GameSettings.ReduceMotion) SetAlpha(0f);
        }

        Sprite Find(string id)
        {
            if (string.IsNullOrEmpty(id) || portraits == null) return null;
            string name = "portrait_" + id;
            foreach (var p in portraits)
                if (p != null && p.name == name) return p;
            return null;
        }

        void Update()
        {
            float step = fadeSeconds <= 0f ? 1f : Time.unscaledDeltaTime / fadeSeconds;
            float goal = _target != null && !_swapping ? 1f : 0f;
            float a = Mathf.MoveTowards(_alpha, goal, step);
            if (_swapping && a <= 0f)
            {
                image.sprite = _target;
                _swapping = false;
            }
            if (!Mathf.Approximately(a, _alpha)) SetAlpha(a);
        }

        void SetAlpha(float a)
        {
            _alpha = a;
            var c = image.color;
            c.a = a;
            image.color = c;
            image.enabled = a > 0f;
            // 떠오를 때 아래에서 조금 올라온다
            if (!GameSettings.ReduceMotion)
                image.rectTransform.anchoredPosition = new Vector2(image.rectTransform.anchoredPosition.x, (1f - a) * -10f);
        }
    }
}

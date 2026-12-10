using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 버튼 왼쪽의 가는 괘선과 테두리를, 마우스를 올리거나 키보드로 고르면 공명색으로 바꾼다.
    /// 퍼즐 보기는 틀려서 막히면 붉게 그어 두고, 그 밖의 막힌 버튼은 괘선만 어둡게 둔다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class ButtonAccent : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] Graphic accent;
        [SerializeField] Outline outline;
        [SerializeField] TMPro.TMP_Text index;
        [SerializeField] bool wrongWhenDisabled; // 퍼즐 보기: 눌러 둘 수 없게 되면 틀린 답이라 붉게 긋는다
        [SerializeField] RectTransform dash;     // 시작 화면 글자 메뉴: 앞의 줄표가 고르면 길어지고 공명색이 된다
        [SerializeField] TMPro.TMP_Text label;   // 시작 화면 글자 메뉴: 글자색 (보통 회색, 고르면 종이색, 막히면 흐림)

        public static readonly Color Line = new Color(0.141f, 0.251f, 0.361f);  // #24405C
        public static readonly Color Teal = new Color(0.247f, 0.820f, 0.769f);  // #3FD1C4
        public static readonly Color Red = new Color(0.878f, 0.337f, 0.294f);   // #E0564B
        static readonly Color Mist = new Color(0.541f, 0.580f, 0.620f);         // #8A949E
        static readonly Color Paper = new Color(0.929f, 0.902f, 0.839f);        // #EDE6D6

        Button _button;
        bool _hover, _selected, _wasInteractable = true;

        void Awake()
        {
            _button = GetComponent<Button>();
            Apply();
        }

        void OnEnable()
        {
            _hover = _selected = false;
            Apply();
        }

        void Update()
        {
            if (_button.interactable == _wasInteractable) return;
            _wasInteractable = _button.interactable;
            Apply();
        }

        public void OnPointerEnter(PointerEventData e) { _hover = true; Apply(); }
        public void OnPointerExit(PointerEventData e) { _hover = false; Apply(); }
        public void OnSelect(BaseEventData e) { _selected = true; Apply(); }
        public void OnDeselect(BaseEventData e) { _selected = false; Apply(); }

        void Apply()
        {
            if (_button == null) return;
            _wasInteractable = _button.interactable;
            bool lit = _button.interactable && (_hover || _selected);
            bool wrong = wrongWhenDisabled && !_button.interactable;
            Color c = wrong ? Red : lit ? Teal : Line;
            if (accent != null) accent.color = c;
            if (outline != null) outline.effectColor = new Color(c.r, c.g, c.b, lit || wrong ? 0.7f : 1f);
            if (index != null) index.color = lit ? Teal : Mist;
            if (dash != null)
            {
                dash.sizeDelta = new Vector2(lit ? 32f : 14f, dash.sizeDelta.y);
                var g = dash.GetComponent<Graphic>();
                if (g != null) g.color = lit ? Teal : new Color(Mist.r, Mist.g, Mist.b, _button.interactable ? 0.7f : 0.3f);
            }
            if (label != null)
                label.color = !_button.interactable ? new Color(Mist.r, Mist.g, Mist.b, 0.4f) : lit ? Paper : Mist;
        }
    }
}

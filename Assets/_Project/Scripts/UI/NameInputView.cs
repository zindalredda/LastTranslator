using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 이름 입력창 (3장 지안의 이름 부르기). Ink의 # input: 태그가 열고,
    /// Enter나 "부르기" 버튼으로 입력한 글자를 돌려준다. 빈 칸으로 보내도 된다 (= 부르지 못함).
    /// </summary>
    public sealed class NameInputView : MonoBehaviour
    {
        [SerializeField] TMP_InputField inputField;
        [SerializeField] Button submitButton;

        Action<string> _onSubmit;

        public bool IsOpen => gameObject.activeSelf;
        public int ClosedFrame { get; private set; } = -1; // 같은 프레임의 Enter가 대사 진행으로 새지 않게

        void Awake()
        {
            submitButton.onClick.AddListener(Submit);
            inputField.onSubmit.AddListener(_ => Submit());
        }

        public void Show(Action<string> onSubmit)
        {
            _onSubmit = onSubmit;
            inputField.text = "";
            gameObject.SetActive(true);
            inputField.Select();
            inputField.ActivateInputField();
        }

        public void Hide() => gameObject.SetActive(false);

        void Submit()
        {
            if (!IsOpen) return;
            string text = inputField.text.Trim();
            Hide();
            ClosedFrame = Time.frameCount;
            var callback = _onSubmit;
            _onSubmit = null;
            callback?.Invoke(text);
        }
    }
}

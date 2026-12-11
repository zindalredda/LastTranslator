using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 가로 줄에 놓인 글자 버튼의 폭을 글 길이에 맞춘다 (언어가 바뀌면 글 길이도 바뀐다).
    /// 폭 = 글 폭 + 앞 여백(대시 자리).
    /// </summary>
    [RequireComponent(typeof(LayoutElement))]
    public sealed class FitLabelWidth : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] float padding = 48;
        [SerializeField] float minWidth = 80;

        LayoutElement _layout;
        string _last;

        void Awake() => _layout = GetComponent<LayoutElement>();

        void LateUpdate()
        {
            if (label == null || label.text == _last) return;
            _last = label.text;
            _layout.preferredWidth = Mathf.Max(minWidth, label.GetPreferredValues(label.text).x + padding);
        }
    }
}

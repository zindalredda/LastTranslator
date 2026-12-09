using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.Sound
{
    /// <summary>
    /// 버튼을 누르면 딸깍. Build Game Scene이 모든 버튼에 붙인다.
    /// 템플릿에서 복제한 버튼(선택지, 슬롯 등)도 Awake에서 다시 연결되므로 소리가 난다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class ButtonSound : MonoBehaviour
    {
        void Awake() => GetComponent<Button>().onClick.AddListener(() =>
        {
            if (AudioDirector.Instance != null) AudioDirector.Instance.Ui();
        });
    }
}

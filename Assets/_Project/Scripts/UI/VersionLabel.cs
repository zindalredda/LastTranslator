using TMPro;
using UnityEngine;

namespace LastTranslator.UI
{
    /// <summary>
    /// 시작 화면 왼쪽 아래 버전. 빌드할 때 BuildSetup이 넣은 버전(예: "0.0.1v11 (Alpha)")을
    /// 실행 중에 읽어 "v0.0.1v11 alpha"로 적는다. 릴리스 이름과 같은 번호가 나온다.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class VersionLabel : MonoBehaviour
    {
        void Awake()
        {
            string v = Application.version.Replace(" (", " ").Replace("(", " ").Replace(")", "").Trim();
            GetComponent<TMP_Text>().text = "v" + v.ToLowerInvariant();
        }
    }
}

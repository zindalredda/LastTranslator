using System.Text.RegularExpressions;
using UnityEngine;

namespace LastTranslator.Game
{
    /// <summary>
    /// 플랫폼 차이를 한곳에 모은다.
    /// 터치 기기(안드로이드)에는 키보드가 없으므로 "(Esc)" "(Tab)" 같은 키 안내를 글자에서 뺀다.
    /// 안드로이드의 뒤로 가기 버튼은 Input System에서 Esc 키로 들어온다.
    /// </summary>
    public static class Platform
    {
        public static bool IsTouch => Application.isMobilePlatform;

        /// <summary>창 모드/전체 화면 전환이 의미 있는 플랫폼인가.</summary>
        public static bool HasWindow =>
            Application.platform == RuntimePlatform.WindowsPlayer ||
            Application.platform == RuntimePlatform.OSXPlayer ||
            Application.platform == RuntimePlatform.LinuxPlayer ||
            Application.isEditor;

        static readonly Regex KeyHint = new Regex(@"\s*\((Esc|Tab|Space|Enter|F\d+)\)");

        /// <summary>터치 기기면 "(Esc)" 같은 키 안내를 지운다.</summary>
        public static string Keys(string text) =>
            IsTouch && !string.IsNullOrEmpty(text) ? KeyHint.Replace(text, "") : text;
    }
}

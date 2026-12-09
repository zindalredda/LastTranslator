using System;
using LastTranslator.Game;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 화면의 실제 크기(mm)에 맞춰 퍼즐 배율을 정한다.
    ///
    /// 캔버스는 1920×1080 기준이라 해상도와 상관없이 비율은 같지만, 실제 크기는 화면마다 다르다.
    /// 27인치 모니터에서 2cm인 64단위 버튼이 6.5인치 폰에서는 4mm라 누르기 어렵다.
    /// 기본 UI(메뉴, 대사 창, HUD)는 PC와 같은 크기로 두고, 터치 기기에서는 퍼즐 판만 키운다.
    /// 화면 높이를 mm로 재서 64단위가 6mm쯤 되는 배율(최대 1.5배)을 구하고, 그 배율이 1보다 크면
    /// CompactLayout의 폰 퍼즐 배치를 켠다 (퍼즐 판을 다시 배치해 그 배율로 키운다).
    ///
    /// PC는 1배 그대로다. 실행 인자 "-uiscale 1.5"로 PC에서도 폰 배치를 미리 볼 수 있다.
    /// 에디터의 Device Simulator에서도 기기 dpi로 계산한다.
    /// </summary>
    [DefaultExecutionOrder(-1000)] // 다른 화면이 템플릿을 복제하기 전에 작은 화면 배치를 먼저 적용
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class UiScale : MonoBehaviour
    {
        const float RefW = 1920f, RefH = 1080f;
        const float MaxZoom = 1.5f;      // 논리 화면이 1280×720보다 작아지지 않는 한도 (작은 화면 배치의 기준)
        const float UnitsPerMm = 10.6f;  // 1mm에 들어가는 UI 단위가 이보다 많으면 키운다 (64단위 ≈ 6mm)

        /// <summary>퍼즐 배율 (PC 1, 폰 1.5 안팎).</summary>
        public static float Zoom { get; private set; } = 1f;
        /// <summary>폰 퍼즐 배치를 쓰는 중인가.</summary>
        public static bool Compact { get; private set; }

        CanvasScaler _scaler;
        int _w, _h;

        void Awake()
        {
            _scaler = GetComponent<CanvasScaler>();
            Refresh();
        }

        void Update()
        {
            // 폴더블 펼침, 멀티 윈도처럼 화면 크기가 바뀌면 다시 잰다
            if (Screen.width != _w || Screen.height != _h) Refresh();
        }

        void Refresh()
        {
            _w = Screen.width;
            _h = Screen.height;
            if (_w <= 0 || _h <= 0) return;

            Zoom = ComputeZoom(_w, _h);
            var reference = new Vector2(RefW, RefH); // 기본 UI는 PC와 같은 크기
            _scaler.referenceResolution = reference;

            // CanvasScaler Expand와 같은 계산: 기준 해상도가 통째로 보이게 맞춘 뒤의 논리 화면 크기
            float s = Mathf.Min(_w / reference.x, _h / reference.y);
            var logical = new Vector2(_w / s, _h / s);
            Compact = Zoom > 1.01f;

            foreach (var item in GetComponentsInChildren<CompactLayout>(true))
                item.Apply(Compact, logical, Zoom);
        }

        static float ComputeZoom(int w, int h)
        {
            float forced = CommandLineZoom();
            if (forced > 0f) return Mathf.Clamp(forced, 1f, MaxZoom);

            bool touch = Platform.IsTouch || SystemInfo.deviceType == DeviceType.Handheld;
            if (!touch) return 1f;

            float dpi = Screen.dpi;
            if (dpi <= 0f) return MaxZoom; // 모르면 폰으로 본다

            float heightMm = h / dpi * 25.4f;                 // 가로 고정이라 높이가 짧은 변
            float logicalH = Mathf.Max(RefH, RefW * h / w);   // 배율 1에서의 논리 높이 (Expand)
            return Mathf.Clamp(logicalH / (heightMm * UnitsPerMm), 1f, MaxZoom);
        }

        /// <summary>"-uiscale 1.5" 또는 "-uiscale=1.5". 없으면 0.</summary>
        static float CommandLineZoom()
        {
            string[] args;
            try { args = Environment.GetCommandLineArgs(); }
            catch { return 0f; }
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string value = null;
                if (a.Equals("-uiscale", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) value = args[i + 1];
                else if (a.StartsWith("-uiscale=", StringComparison.OrdinalIgnoreCase)) value = a.Substring(9);
                if (value != null && float.TryParse(value, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float z))
                    return z;
            }
            return 0f;
        }
    }
}

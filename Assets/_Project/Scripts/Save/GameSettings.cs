using System;
using UnityEngine;

namespace LastTranslator.Save
{
    /// <summary>
    /// 설정 화면의 값. PlayerPrefs에 저장되고 세이브 슬롯과 상관없이 유지된다.
    /// 각 항목은 단계(index)로 저장하고, 화면에는 Labels의 글자로 보여 준다.
    /// </summary>
    public static class GameSettings
    {
        public enum Key { TextSpeed, Auto, Timer, Motion, Screen, Volume, Music, Sfx, TextSize, ToneMarks, Language }

        public sealed class Option
        {
            public Key key;
            public string title;
            public string[] labels;
            public int defaultIndex;
            public string help;
        }

        static readonly string[] Percent = { "0", "10", "20", "30", "40", "50", "60", "70", "80", "90", "100" };

        public static readonly Option[] Options =
        {
            // 처음에는 기기 언어가 한국어면 한국어, 아니면 영어
            new Option { key = Key.Language, title = "언어 / Language", labels = new[] { "한국어", "English" },
                defaultIndex = Application.systemLanguage == SystemLanguage.Korean ? 0 : 1 },
            new Option { key = Key.TextSpeed, title = "글자 속도", labels = new[] { "느리게", "보통", "빠르게", "한 번에" }, defaultIndex = 1 },
            new Option { key = Key.TextSize, title = "글자 크기", labels = new[] { "작게", "보통", "크게", "아주 크게" }, defaultIndex = 1,
                help = "대사, 이름표, 선택지, 대화 기록, 설정 자료집의 글자 크기. 대사가 상자를 넘치면 조금 줄어듭니다." },
            new Option { key = Key.Auto, title = "자동 진행", labels = new[] { "끔", "느리게", "보통", "빠르게" }, defaultIndex = 0,
                help = "대사가 다 나오면 잠시 뒤 저절로 넘어갑니다. 선택지와 퍼즐에서는 멈춥니다." },
            new Option { key = Key.Timer, title = "제한 시간 선택지", labels = new[] { "보통", "1.5배", "2배" }, defaultIndex = 0,
                help = "시간이 정해진 선택지의 남은 시간을 늘립니다. 시간이 다 되면 생기는 일은 같습니다." },
            new Option { key = Key.Motion, title = "화면 흔들림", labels = new[] { "켬", "줄임" }, defaultIndex = 0,
                help = "진동, 번쩍임, 자아 연출의 맥동을 약하게 합니다." },
            new Option { key = Key.ToneMarks, title = "결 모양 표시", labels = new[] { "켬", "끔" }, defaultIndex = 0,
                help = "문양 옆에 결마다 다른 모양을 띄웁니다. 맑음 원, 흐림 물결, 바람 마름모, 열림 끊긴 고리, 아픔 가시." },
            new Option { key = Key.Screen, title = "화면", labels = new[] { "전체 화면", "창 모드" }, defaultIndex = 0 },
            new Option { key = Key.Volume, title = "전체 음량", labels = Percent, defaultIndex = 8 },
            new Option { key = Key.Music, title = "음악", labels = Percent, defaultIndex = 7 },
            new Option { key = Key.Sfx, title = "효과음·환경음", labels = Percent, defaultIndex = 8,
                help = "공명어 울림, 장소의 소리, 버튼 소리. 자아가 흔들릴 때 깔리는 낮은 울림도 여기에 따릅니다." },
        };

        public static event Action Changed;

        static string Pref(Key k) => "settings." + k;

        public static int Get(Key k)
        {
            var o = Find(k);
            return Mathf.Clamp(PlayerPrefs.GetInt(Pref(k), o.defaultIndex), 0, o.labels.Length - 1);
        }

        public static void Set(Key k, int index)
        {
            var o = Find(k);
            PlayerPrefs.SetInt(Pref(k), Mathf.Clamp(index, 0, o.labels.Length - 1));
            PlayerPrefs.Save();
            Apply();
            Changed?.Invoke();
        }

        public static void ResetAll()
        {
            foreach (var o in Options)
                if (o.key != Key.Language) PlayerPrefs.DeleteKey(Pref(o.key)); // 언어는 그대로
            PlayerPrefs.Save();
            Apply();
            Changed?.Invoke();
        }

        public static Option Find(Key k) => Array.Find(Options, o => o.key == k);
        public static string Label(Key k) => Find(k).labels[Get(k)];

        // ── 게임에서 쓰는 값 ─────────────────────────────

        /// <summary>초당 글자 수. 0이면 한 번에.</summary>
        public static float CharsPerSecond
        {
            get
            {
                switch (Get(Key.TextSpeed))
                {
                    case 0: return 22f;
                    case 1: return 45f;
                    case 2: return 90f;
                    default: return 0f;
                }
            }
        }

        public static bool AutoAdvance => Get(Key.Auto) > 0;

        /// <summary>대사가 다 나온 뒤 넘어가기까지 기다리는 시간. 긴 대사일수록 조금 더 기다린다.</summary>
        public static float AutoDelay(int length)
        {
            float baseDelay = Get(Key.Auto) == 1 ? 2.4f : Get(Key.Auto) == 2 ? 1.5f : 0.8f;
            return baseDelay + length * 0.03f;
        }

        public static float TimerScale
        {
            get
            {
                switch (Get(Key.Timer))
                {
                    case 1: return 1.5f;
                    case 2: return 2f;
                    default: return 1f;
                }
            }
        }

        public static bool ReduceMotion => Get(Key.Motion) == 1;

        /// <summary>글자 크기 배율.</summary>
        public static float TextScale
        {
            get
            {
                switch (Get(Key.TextSize))
                {
                    case 0: return 0.9f;
                    case 2: return 1.15f;
                    case 3: return 1.3f;
                    default: return 1f;
                }
            }
        }

        /// <summary>문양 옆에 결 모양을 띄울지 (색만으로 결을 가리지 않게).</summary>
        public static bool ShowToneMarks => Get(Key.ToneMarks) == 0;
        public static float Volume => Get(Key.Volume) / 10f;
        public static float MusicVolume => Get(Key.Music) / 10f;
        public static float SfxVolume => Get(Key.Sfx) / 10f;

        /// <summary>화면 모드와 음량을 실제로 적용한다. 게임 시작 때와 값이 바뀔 때 부른다.</summary>
        public static void Apply()
        {
            AudioListener.volume = Volume;
#if !UNITY_EDITOR && (UNITY_STANDALONE)
            ApplyScreen(Get(Key.Screen) == 0);
#endif
        }

#if !UNITY_EDITOR && (UNITY_STANDALONE)
        /// <summary>
        /// 전체 화면은 늘 모니터의 원래 해상도로 그린다.
        /// Unity는 마지막 창 크기(예: 1600×900)를 기억했다가 전체 화면에서도 그 해상도로 그린 뒤 모니터에 맞춰 늘리는데,
        /// 그러면 글자와 그림이 전부 뿌옇게 보인다. 모드만 바꾸지 말고 해상도까지 맞춘다.
        /// 창 모드로 바꿀 때는 모니터의 4/5쯤 되는 16:9 창으로 연다 (이미 창 모드면 크기는 건드리지 않는다).
        /// </summary>
        static void ApplyScreen(bool full)
        {
            var display = Screen.mainWindowDisplayInfo;
            int dw = display.width, dh = display.height;
            if (dw <= 0 || dh <= 0)
            {
                dw = Screen.currentResolution.width;
                dh = Screen.currentResolution.height;
            }

            if (full)
            {
                if (Screen.fullScreenMode != FullScreenMode.FullScreenWindow || Screen.width != dw || Screen.height != dh)
                    Screen.SetResolution(dw, dh, FullScreenMode.FullScreenWindow);
            }
            else if (Screen.fullScreenMode != FullScreenMode.Windowed)
            {
                int w = Mathf.Min(1920, Mathf.RoundToInt(dw * 0.8f));
                int h = Mathf.RoundToInt(w * 9f / 16f);
                if (h > dh * 0.85f)
                {
                    h = Mathf.RoundToInt(dh * 0.8f);
                    w = Mathf.RoundToInt(h * 16f / 9f);
                }
                Screen.SetResolution(w, h, FullScreenMode.Windowed);
            }
        }
#endif
    }
}

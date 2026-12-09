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
        public enum Key { TextSpeed, Auto, Timer, Motion, Screen, Volume, Music, Sfx }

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
            new Option { key = Key.TextSpeed, title = "글자 속도", labels = new[] { "느리게", "보통", "빠르게", "한 번에" }, defaultIndex = 1 },
            new Option { key = Key.Auto, title = "자동 진행", labels = new[] { "끔", "느리게", "보통", "빠르게" }, defaultIndex = 0,
                help = "대사가 다 나오면 잠시 뒤 저절로 넘어갑니다. 선택지와 퍼즐에서는 멈춥니다." },
            new Option { key = Key.Timer, title = "제한 시간 선택지", labels = new[] { "보통", "1.5배", "2배" }, defaultIndex = 0,
                help = "시간이 정해진 선택지의 남은 시간을 늘립니다. 시간이 다 되면 생기는 일은 같습니다." },
            new Option { key = Key.Motion, title = "화면 흔들림", labels = new[] { "켬", "줄임" }, defaultIndex = 0,
                help = "진동, 번쩍임, 자아 연출의 맥동을 약하게 합니다." },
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
            foreach (var o in Options) PlayerPrefs.DeleteKey(Pref(o.key));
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
        public static float Volume => Get(Key.Volume) / 10f;
        public static float MusicVolume => Get(Key.Music) / 10f;
        public static float SfxVolume => Get(Key.Sfx) / 10f;

        /// <summary>화면 모드와 음량을 실제로 적용한다. 게임 시작 때와 값이 바뀔 때 부른다.</summary>
        public static void Apply()
        {
            AudioListener.volume = Volume;
#if !UNITY_EDITOR && (UNITY_STANDALONE)
            bool full = Get(Key.Screen) == 0;
            if (Screen.fullScreen != full)
                Screen.fullScreenMode = full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
#endif
        }
    }
}

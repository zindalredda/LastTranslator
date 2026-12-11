using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LastTranslator.EditorTools
{
    /// <summary>
    /// 안드로이드·윈도우 빌드 설정을 한 번에 맞추고, 윈도우 빌드를 만든다.
    ///   Apply Build Settings: 빌드 씬(Game 하나), 가로 고정, 안드로이드 IL2CPP + ARM64,
    ///                         노치 바깥에 그리지 않음, 윈도우 전체 화면 창.
    ///   Build Windows: Builds/Windows/LastTranslator.exe
    /// </summary>
    public static class BuildSetup
    {
        const string GameScene = "Assets/_Project/Scenes/Game.unity";

        [MenuItem("Last Translator/Build/Apply Build Settings")]
        public static void Apply()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GameScene, true) };

            // 화면은 1920×1080 가로 기준. 세로로 돌아가지 않게
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // 안드로이드: 구글 플레이는 64비트(ARM64)가 필수이고, ARM64는 IL2CPP로만 빌드된다
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.renderOutsideSafeArea = false; // 카메라 구멍·노치 쪽에는 그리지 않는다
            if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel26)
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            // 윈도우
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;

            AssetDatabase.SaveAssets();
            Debug.Log("[BuildSetup] 빌드 설정을 맞췄습니다: 씬 1개, 가로 고정, Android IL2CPP/ARM64, Windows 전체 화면 창.");
        }

        [MenuItem("Last Translator/Build/Build Windows")]
        public static void BuildWindows()
        {
            Apply();
            string path = Path.Combine("Builds", "Windows", "LastTranslator.exe");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { GameScene },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            Log(report, path);
        }

        [MenuItem("Last Translator/Build/Build Android (APK)")]
        public static void BuildAndroid()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[BuildSetup] Android Build Support 모듈이 없습니다. Unity Hub → 설치 → 모듈 추가에서 Android Build Support(OpenJDK, SDK & NDK 포함)를 설치하세요.");
                return;
            }
            Apply();
            EditorUserBuildSettings.buildAppBundle = false;
            string path = Path.Combine("Builds", "Android", "LastTranslator.apk");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { GameScene },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            });
            Log(report, path);
        }

        /// <summary>
        /// 웹 빌드: Builds/Web. GitHub Pages는 .gz에 압축 헤더를 붙여 주지 않으므로
        /// 브라우저에서 직접 푸는 방식(decompression fallback)으로 만든다.
        /// </summary>
        [MenuItem("Last Translator/Build/Build Web")]
        public static void BuildWeb()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogError("[BuildSetup] Web Build Support 모듈이 없습니다. Unity Hub → 설치 → 모듈 추가에서 Web Build Support를 설치하세요.");
                return;
            }
            Apply();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "PROJECT:FullWindow"; // Assets/WebGLTemplates/FullWindow: 브라우저 창을 꽉 채운다
            string path = Path.Combine("Builds", "Web");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { GameScene },
                locationPathName = path,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });
            Log(report, path);
        }

        static void Log(BuildReport report, string path)
        {
            var s = report.summary;
            if (s.result == BuildResult.Succeeded)
                Debug.Log($"[BuildSetup] 빌드 성공: {path}  ({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime.TotalSeconds:0}초, 경고 {s.totalWarnings})");
            else
                Debug.LogError($"[BuildSetup] 빌드 실패 ({s.result}): 오류 {s.totalErrors}개. 콘솔의 빨간 줄을 확인하세요.");
        }
    }
}

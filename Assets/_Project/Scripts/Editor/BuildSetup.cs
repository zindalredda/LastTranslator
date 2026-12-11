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

        // ── 버전과 앱 정보: 빌드할 때마다 여기서 PlayerSettings에 넣는다 ──
        // 릴리스 이름(v0.1.0v1-beta)과 게임 화면 표시(v0.1.0v1 beta)가 같은 번호를 쓴다.
        // 새 버전을 낼 때 Release와 AndroidCode를 함께 1씩 올린다 (안드로이드는 코드가 커야 업데이트로 깔린다).
        public const string Version = "0.1.0";
        public const int Release = 1;
        public const string Stage = "Beta";
        public const int AndroidCode = 100 + Release; // 베타는 100번대: 알파 마지막(11)보다 커야 업데이트로 깔린다
        public const string AppId = "com.s2agu.lasttranslator";
        public const string AppName = "마지막 번역가";
        public static string FullVersion => $"{Version}v{Release} ({Stage})";

        [MenuItem("Last Translator/Build/Apply Build Settings")]
        public static void Apply()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GameScene, true) };

            PlayerSettings.bundleVersion = FullVersion;
            PlayerSettings.productName = AppName; // 창 제목, 휴대폰 홈 화면 이름. PC 세이브 폴더 이름도 바뀌어 SaveMigration이 옛 폴더에서 옮겨 온다
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, AppId);
            PlayerSettings.Android.bundleVersionCode = AndroidCode;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto; // 설치된 가장 높은 API (구글 플레이 요구)
            ConfigureSigning();

            // 개인정보: 게임은 아무것도 모으거나 보내지 않는다 (Tools/Store/privacy.html).
            // 유니티 엔진의 사용 통계 전송도 끈다.
            PlayerSettings.enableCrashReportAPI = false;
            var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var analytics = player.FindProperty("submitAnalytics");
            if (analytics != null && analytics.boolValue) { analytics.boolValue = false; player.ApplyModifiedPropertiesWithoutUndo(); }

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
            if (report.summary.result == BuildResult.Succeeded) CopyNotices(Path.GetDirectoryName(path));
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
            if (report.summary.result == BuildResult.Succeeded) CopyNotices(path);
            Log(report, path);
        }

        /// <summary>
        /// 안드로이드 서명. 정식 키가 있으면 그 키로, 없으면 유니티 개발용 키로 서명한다.
        /// 정식 키를 쓰려면 Unity → Project Settings → Player → Android → Publishing Settings → Keystore Manager에서
        /// 키 저장소를 만든 뒤(비밀번호는 직접 정하고 따로 보관), 아래 환경 변수를 정해 두고 Unity를 연다.
        ///   LT_KEYSTORE       키 저장소 파일 경로 (예: D:\Keys\lasttranslator.keystore, 프로젝트 폴더 밖)
        ///   LT_KEYSTORE_PASS  키 저장소 비밀번호
        ///   LT_KEY_ALIAS      키 이름
        ///   LT_KEY_PASS       키 비밀번호
        /// 키를 잃어버리면 같은 앱으로 업데이트를 낼 수 없으니 키 파일과 비밀번호를 꼭 백업한다.
        /// </summary>
        public static bool ConfigureSigning()
        {
            string store = System.Environment.GetEnvironmentVariable("LT_KEYSTORE");
            string storePass = System.Environment.GetEnvironmentVariable("LT_KEYSTORE_PASS");
            string alias = System.Environment.GetEnvironmentVariable("LT_KEY_ALIAS");
            string keyPass = System.Environment.GetEnvironmentVariable("LT_KEY_PASS");
            bool ok = !string.IsNullOrEmpty(store) && File.Exists(store) && !string.IsNullOrEmpty(storePass) && !string.IsNullOrEmpty(alias);
            PlayerSettings.Android.useCustomKeystore = ok;
            if (!ok)
            {
                Debug.Log("[BuildSetup] 정식 서명 키가 없어 개발용 키로 서명합니다 (LT_KEYSTORE 등 환경 변수 참고).");
                return false;
            }
            PlayerSettings.Android.keystoreName = store;
            PlayerSettings.Android.keystorePass = storePass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = string.IsNullOrEmpty(keyPass) ? storePass : keyPass;
            Debug.Log("[BuildSetup] 정식 서명 키로 서명합니다.");
            return true;
        }

        /// <summary>
        /// 구글 플레이(비공개 테스트 포함)에 올리는 AAB. 플레이는 apk 대신 AAB만 받고, 정식 서명 키가 있어야 한다.
        /// Builds/Android/LastTranslator.aab
        /// </summary>
        [MenuItem("Last Translator/Build/Build Android (AAB, Google Play)")]
        public static void BuildAndroidBundle()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[BuildSetup] Android Build Support 모듈이 없습니다.");
                return;
            }
            Apply();
            if (!PlayerSettings.Android.useCustomKeystore)
            {
                Debug.LogError("[BuildSetup] 구글 플레이용 AAB는 정식 서명 키가 있어야 합니다. BuildSetup.ConfigureSigning 설명대로 키를 만들고 환경 변수를 정하세요.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            EditorUserBuildSettings.buildAppBundle = true;
            string path = Path.Combine("Builds", "Android", "LastTranslator.aab");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { GameScene },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            });
            EditorUserBuildSettings.buildAppBundle = false;
            Log(report, path);
        }

        /// <summary>라이선스 원문(Tools/Licenses)을 빌드 폴더에 함께 넣는다.</summary>
        static void CopyNotices(string folder)
        {
            const string src = "Tools/Licenses";
            if (!Directory.Exists(src) || !Directory.Exists(folder)) return;
            string dst = Path.Combine(folder, "Licenses");
            Directory.CreateDirectory(dst);
            foreach (var f in Directory.GetFiles(src, "*.txt"))
                File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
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

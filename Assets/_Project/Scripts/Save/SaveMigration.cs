using System;
using System.IO;
using UnityEngine;

namespace LastTranslator.Save
{
    /// <summary>
    /// 앱 이름을 "LastTranslator"에서 "마지막 번역가"로 바꾸면서 PC의 세이브 폴더 이름도 바뀌었다
    /// (…/LocalLow/S2agu/LastTranslator → …/LocalLow/S2agu/마지막 번역가).
    /// 새 폴더에 세이브가 하나도 없고 옛 폴더에 있으면, 게임이 뜨기 전에 옛 파일을 복사해 온다 (옛 폴더는 그대로 둔다).
    /// 설정(글자 속도 등)은 PC에서 한 번 기본값으로 돌아간다.
    /// </summary>
    public static class SaveMigration
    {
        const string OldFolder = "LastTranslator";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Run()
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer
                && Application.platform != RuntimePlatform.OSXPlayer
                && Application.platform != RuntimePlatform.LinuxPlayer) return;
            try
            {
                string now = Application.persistentDataPath;
                var parent = Directory.GetParent(now);
                if (parent == null) return;
                string old = Path.Combine(parent.FullName, OldFolder);
                if (string.Equals(Path.GetFullPath(old).TrimEnd('\\', '/'), Path.GetFullPath(now).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase)) return;
                if (!Directory.Exists(old)) return;
                Directory.CreateDirectory(now);
                if (Directory.GetFiles(now, "save_*.json").Length > 0 || File.Exists(Path.Combine(now, "meta.json"))) return;
                int copied = 0;
                foreach (var f in Directory.GetFiles(old, "*.json"))
                {
                    string name = Path.GetFileName(f);
                    if (!name.StartsWith("save_") && name != "meta.json") continue;
                    File.Copy(f, Path.Combine(now, name), false);
                    copied++;
                }
                if (copied > 0) Debug.Log($"[SaveMigration] 옛 세이브 폴더에서 {copied}개를 옮겨 왔습니다: {old}");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveMigration] 옛 세이브를 옮기지 못했습니다: " + e.Message);
            }
        }
    }
}

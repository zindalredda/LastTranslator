using System.IO;
using Ink.UnityIntegration;
using UnityEditor;
using UnityEngine;

namespace LastTranslator.EditorTools
{
    /// <summary>
    /// ink-unity-integration 2.x는 main.ink를 컴파일한 결과를 InkFile 에셋 안에만 두고
    /// main.json을 따로 쓰지 않는다. 게임 씬은 main.json(TextAsset)을 읽으므로,
    /// main.ink가 다시 임포트될 때마다(ch*.ink를 고치면 main.ink도 다시 임포트된다)
    /// 컴파일된 JSON을 main.json에 옮겨 적는다.
    /// 메뉴 "Last Translator/Recompile Ink"로 직접 실행할 수도 있다.
    /// </summary>
    public class InkJsonSync : AssetPostprocessor
    {
        const string InkPath = "Assets/_Project/Ink/main.ink";
        const string JsonPath = "Assets/_Project/Ink/main.json";

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported)
            {
                if (path == InkPath)
                {
                    Sync(false);
                    return;
                }
            }
        }

        [MenuItem("Last Translator/Recompile Ink")]
        static void RecompileMenu()
        {
            // 강제로 다시 임포트하면 위의 후처리에서 main.json이 갱신된다.
            AssetDatabase.ImportAsset(InkPath, ImportAssetOptions.ForceUpdate);
            Sync(true);
        }

        static void Sync(bool verbose)
        {
            var ink = AssetDatabase.LoadAssetAtPath<InkFile>(InkPath);
            if (ink == null) return;
            if (ink.hasErrors || !ink.isCompiled)
            {
                Debug.LogError("[Ink] main.ink 컴파일 오류가 있어 main.json을 갱신하지 않았습니다. Console의 Ink Error를 확인하세요.");
                return;
            }

            var full = Path.GetFullPath(JsonPath);
            var json = ink.storyJson;
            if (File.Exists(full) && File.ReadAllText(full) == json)
            {
                if (verbose) Debug.Log("[Ink] main.json이 이미 최신입니다.");
                return;
            }

            File.WriteAllText(full, json);
            AssetDatabase.ImportAsset(JsonPath);
            Debug.Log("[Ink] main.json을 갱신했습니다.");
        }
    }
}

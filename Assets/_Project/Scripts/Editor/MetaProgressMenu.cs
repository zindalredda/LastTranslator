#if UNITY_EDITOR
using System.Linq;
using LastTranslator.Glyphs;
using LastTranslator.Story;
using UnityEditor;
using UnityEngine;

namespace LastTranslator.EditorTools
{
    /// <summary>다회차 힌트를 확인하기 위한 개발용 메뉴. 5장이 없어도 "엔딩을 본 상태"를 만들 수 있다.</summary>
    public static class MetaProgressMenu
    {
        [MenuItem("Last Translator/Replay Record/Mark All Endings Seen")]
        static void MarkAll()
        {
            MetaProgress.Overwrite(new[] { "A", "B", "C", "D", "E" });
            Debug.Log("[Replay Record] 엔딩 A~E를 본 것으로 기록했습니다. 다회차 힌트가 나옵니다.");
        }

        [MenuItem("Last Translator/Replay Record/Reset (First Playthrough)")]
        static void Reset()
        {
            MetaProgress.Overwrite(new string[0]);
            Debug.Log("[Replay Record] 기록을 지웠습니다. 첫 회차로 플레이합니다.");
        }

        [MenuItem("Last Translator/Replay Record/Lexicon: Learn All Words")]
        static void LearnAll()
        {
            MetaProgress.OverwriteWords(Lexicon.All.Select(e => new MetaProgress.WordRecord { key = e.Key, chapter = 0, example = "" }));
            Debug.Log($"[Replay Record] 공명어 도감 {Lexicon.All.Count}칸을 모두 해독한 것으로 기록했습니다.");
        }

        [MenuItem("Last Translator/Replay Record/Lexicon: Reset")]
        static void ResetWords()
        {
            MetaProgress.OverwriteWords(new MetaProgress.WordRecord[0]);
            Debug.Log("[Replay Record] 공명어 도감을 비웠습니다.");
        }

        [MenuItem("Last Translator/Replay Record/Show")]
        static void Show()
        {
            Debug.Log($"[Replay Record] 본 엔딩: {string.Join(", ", MetaProgress.Endings)} (없으면 첫 회차) · 해독한 어휘 {Lexicon.LearnedCount} / {Lexicon.All.Count} · {MetaProgress.FilePath}");
        }
    }
}
#endif

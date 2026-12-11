using System;
using System.IO;
using LastTranslator.Core;
using LastTranslator.Story;
using UnityEngine;

namespace LastTranslator.Save
{
    /// <summary>
    /// 세이브 = Ink 체크포인트 상태 JSON + 화면 복원용 메타데이터.
    /// 게이지와 플래그는 모두 Ink 안에 있어 따로 저장하지 않는다.
    /// 슬롯 0은 자동 저장(선택지가 나올 때, 장면이 바뀔 때), 1~6은 수동 저장.
    /// 위치: Application.persistentDataPath/save_{slot}.json
    /// 회차 기록(본 엔딩)은 세이브와 따로 meta.json에 남는다 (MetaProgress).
    /// </summary>
    public static class SaveSystem
    {
        public const int AutoSlot = 0;
        public const int SlotCount = 7; // 자동 1 + 수동 6
        const int Version = 2;

        [Serializable]
        public sealed class SaveFile
        {
            public int version = Version;
            public string savedAt;
            public long savedTicks;
            public int chapter;
            public string scene;
            public string speaker;
            public string line;
            /// <summary>저장할 때 자아가 위험 구간이었는지. 슬롯 이름이 "해원" 대신 "여기"가 된다.</summary>
            public bool egoDanger;
            /// <summary>엔딩 뒤 슬롯 이름 (Ink save_name). A·C·D "윤해원", B "여기", E "윤해원 · 곁".</summary>
            public string owner;
            /// <summary>엔딩을 본 뒤의 자동 저장인지. 이어하기 대상에서 빠진다.</summary>
            public bool ended;
            public string inkState;
            /// <summary>저장할 때의 대본 지문과 장면(knot), 그 장면 직전 상태. 대본이 바뀐 뒤 불러올 때 쓴다 (v11부터).</summary>
            public string scriptHash;
            public string knot;
            public string knotState;

            /// <summary>엔딩 뒤 세이브. 예전 파일은 ended가 없으니 엔딩에서만 붙는 owner로 판단한다.</summary>
            public bool IsEnded => ended || !string.IsNullOrEmpty(owner);

            public string OwnerName => !string.IsNullOrEmpty(owner) ? owner : egoDanger ? "여기" : "해원";
        }

        static string PathOf(int slot) => Path.Combine(Application.persistentDataPath, $"save_{slot}.json");

        public static bool Save(StoryRunner runner, int slot, bool ended = false)
        {
            if (string.IsNullOrEmpty(runner.Checkpoint)) return false;
            var now = DateTime.Now;
            var file = new SaveFile
            {
                savedAt = now.ToString("yyyy-MM-dd HH:mm"),
                savedTicks = now.Ticks,
                chapter = runner.Chapter,
                scene = runner.CurrentScene,
                speaker = runner.LastSpeaker,
                line = runner.LastLine,
                egoDanger = runner.Variables.State.EgoBand == EgoBand.Danger,
                owner = runner.Story.variablesState["save_name"] as string ?? "",
                ended = ended,
                inkState = runner.Checkpoint,
                scriptHash = runner.ScriptHash,
                knot = runner.Knot,
                knotState = runner.KnotCheckpoint,
            };
            try
            {
                // 쓰다가 꺼져도 이전 세이브가 남도록 임시 파일에 쓰고 바꿔 넣는다
                string path = PathOf(slot), tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(file));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] 슬롯 {slot} 저장 실패: {e.Message}");
                return false;
            }
        }

        /// <summary>슬롯 정보. 없거나 읽을 수 없으면 null.</summary>
        public static SaveFile Read(int slot)
        {
            string path = PathOf(slot);
            if (!File.Exists(path)) return null;
            try
            {
                var file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(path));
                return file != null && !string.IsNullOrEmpty(file.inkState) ? file : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] 슬롯 {slot} 읽기 실패: {e.Message}");
                return null;
            }
        }

        public static bool Load(StoryRunner runner, int slot)
        {
            var file = Read(slot);
            if (file == null) return false;
            LastLoadRestartedScene = false;
            try
            {
                bool scriptChanged = !string.IsNullOrEmpty(file.scriptHash) && file.scriptHash != runner.ScriptHash
                                     && !string.IsNullOrEmpty(file.knot) && !string.IsNullOrEmpty(file.knotState);
                if (scriptChanged)
                {
                    // 업데이트로 대본이 바뀌었다: 저장한 줄 대신 그 장면 처음부터
                    try
                    {
                        runner.BeginAtKnot(file.knotState, file.knot, file.inkState, file.scene);
                        LastLoadRestartedScene = true;
                    }
                    catch (Exception e)
                    {
                        // 장면이 대본에서 사라졌다: 저장한 위치 그대로 시도한다
                        Debug.LogWarning($"[Save] 장면 {file.knot}을 찾지 못해 저장 위치에서 잇습니다: {e.Message}");
                        runner.BeginFrom(file.inkState, file.scene);
                    }
                }
                else runner.BeginFrom(file.inkState, file.scene, file.knot, file.knotState);
                return true;
            }
            catch (Exception e)
            {
                // Ink 내용이 크게 바뀌어 예전 세이브의 위치가 사라진 경우 등
                Debug.LogWarning($"[Save] 슬롯 {slot}을 불러오지 못함: {e.Message}");
                return false;
            }
        }

        /// <summary>마지막 불러오기가 대본이 바뀌어 장면 처음부터 시작했는지 (안내 문구용).</summary>
        public static bool LastLoadRestartedScene { get; private set; }

        public static bool Exists(int slot) => Read(slot) != null;

        public static void Delete(int slot)
        {
            string path = PathOf(slot);
            if (File.Exists(path)) File.Delete(path);
        }

        /// <summary>자동 저장을 포함한 모든 슬롯을 지운다.</summary>
        public static void DeleteAll()
        {
            for (int i = 0; i < SlotCount; i++) Delete(i);
        }

        /// <summary>가장 최근에 저장된 슬롯 (이어하기). 없으면 -1.</summary>
        public static int LatestSlot()
        {
            int best = -1;
            long ticks = long.MinValue;
            for (int i = 0; i < SlotCount; i++)
            {
                var f = Read(i);
                if (f != null && f.savedTicks > ticks)
                {
                    ticks = f.savedTicks;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>
        /// 이어하기 슬롯. 가장 최근 세이브가 엔딩 뒤 세이브면 이야기가 끝난 것이므로 -1.
        /// 새로 시작해서 저장되면 다시 켜진다.
        /// </summary>
        public static int ContinueSlot()
        {
            int slot = LatestSlot();
            if (slot < 0) return -1;
            var f = Read(slot);
            return f != null && !f.IsEnded ? slot : -1;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastTranslator.Story
{
    /// <summary>
    /// 회차를 넘어 남는 기록: 본 엔딩과 해독한 공명어 어휘 (persistentDataPath/meta.json).
    /// 세이브 슬롯과 따로 둔다: 새 게임을 시작해도 지워지지 않는다.
    /// Ink에서는 replay() (엔딩을 하나라도 봤는지), seen_ending("C")로 읽는다.
    /// 엔딩 장면 줄에 # ending: C 태그를 달면 여기에 기록된다.
    /// </summary>
    public static class MetaProgress
    {
        [Serializable]
        class Data
        {
            public List<string> endings = new List<string>();
            public List<long> endingTicks = new List<long>();  // endings와 같은 순서. 예전 기록에는 없을 수 있다
            public List<WordRecord> words = new List<WordRecord>();
            public List<string> people = new List<string>();      // 만난 순서 (People 열쇠)
            public List<string> coached = new List<string>();     // 도감 안내를 본 퍼즐 id
            public bool archiveAnnounced;                          // 설정 자료집이 열렸다고 알렸는가
            public int endlessBest;                                // 무한 해독 최고 연속 기록
            public List<int> read = new List<int>();               // 읽은 대사 (LineHash). 건너뛰기용
            public RunSummary lastRun = new RunSummary();           // 가장 최근에 끝낸 회차 (엔딩 기록의 실마리용)
        }

        /// <summary>100% 클리어: 엔딩 A~E를 모두 봤다. 설정 자료집이 열린다.</summary>
        public static readonly string[] AllEndings = { "A", "B", "C", "D", "E" };

        /// <summary>끝낸 회차 하나의 마지막 값. 엔딩 기록 화면이 "E까지 무엇이 모자랐는지"를 보여 줄 때 쓴다.</summary>
        [Serializable]
        public sealed class RunSummary
        {
            public string ending = "";
            public int resonance, ego, trust, distortion, refusal, father;
            public bool heardThree;
        }

        /// <summary>도감 한 칸. key는 Lexicon의 열쇠("core:Light", "tone:Pain" ...).</summary>
        [Serializable]
        public sealed class WordRecord
        {
            public string key;
            public int chapter;     // 처음 해독한 장
            public string example;  // 그때 해원이 옮긴 말
            public long ticks;
        }

        static Data _data;
        static HashSet<int> _read;
        static bool _readDirty;

        /// <summary>대사 한 줄의 열쇠. 화자와 글이 같으면 같은 줄로 본다 (FNV-1a, 실행마다 같은 값).</summary>
        public static int LineHash(string speaker, string text)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in (speaker ?? "") + "\u0001" + (text ?? "")) { h ^= c; h *= 16777619; }
                return (int)h;
            }
        }

        static HashSet<int> ReadSet => _read ??= new HashSet<int>(D.read);

        public static bool IsRead(int line) => ReadSet.Contains(line);

        /// <summary>읽은 줄로 표시한다. 파일에는 Flush 때 한꺼번에 쓴다.</summary>
        public static void MarkRead(int line)
        {
            if (!ReadSet.Add(line)) return;
            D.read.Add(line);
            _readDirty = true;
        }

        /// <summary>읽은 줄 표시를 파일에 남긴다 (자동 저장할 때).</summary>
        public static void Flush()
        {
            if (!_readDirty) return;
            _readDirty = false;
            Save();
        }

        public static string FilePath => Path.Combine(Application.persistentDataPath, "meta.json");

        static Data D
        {
            get
            {
                if (_data != null) return _data;
                _data = new Data();
                try
                {
                    if (File.Exists(FilePath))
                        _data = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath)) ?? new Data();
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[MetaProgress] 기록을 읽지 못해 새로 시작합니다: " + e.Message);
                }
                return _data;
            }
        }

        public static bool IsReplay => D.endings.Count > 0;

        /// <summary>무한 해독: 엔딩을 하나라도 보면 시작 화면에서 열린다.</summary>
        public static bool EndlessUnlocked => D.endings.Count > 0;

        public static int EndlessBest => D.endlessBest;

        /// <summary>연속 해독 수를 남긴다. 최고 기록을 넘었으면 true.</summary>
        public static bool RecordEndless(int streak)
        {
            if (streak <= D.endlessBest) return false;
            D.endlessBest = streak;
            Save();
            return true;
        }

        public static bool HasSeen(string ending) => D.endings.Contains(ending);

        public static IReadOnlyList<string> Endings => D.endings;

        public static bool IsComplete => Array.TrueForAll(AllEndings, HasSeen);

        /// <summary>100%를 막 달성해 아직 알리지 않았으면 true를 돌려주고 알린 것으로 기록한다.</summary>
        public static bool TakeArchiveAnnouncement()
        {
            if (!IsComplete || D.archiveAnnounced) return false;
            D.archiveAnnounced = true;
            Save();
            return true;
        }

        public static void RecordEnding(string ending)
        {
            if (string.IsNullOrEmpty(ending) || D.endings.Contains(ending)) return;
            D.endings.Add(ending);
            while (D.endingTicks.Count < D.endings.Count - 1) D.endingTicks.Add(0);
            D.endingTicks.Add(DateTime.Now.Ticks);
            Save();
        }

        /// <summary>엔딩에 닿은 회차의 마지막 값을 남긴다 (엔딩을 이미 봤어도 덮어쓴다).</summary>
        public static void RecordRun(string ending, Core.GameState s)
        {
            if (string.IsNullOrEmpty(ending) || s == null) return;
            D.lastRun = new RunSummary
            {
                ending = ending, resonance = s.Resonance, ego = s.Ego, trust = s.Trust,
                distortion = s.DistortionCount, refusal = s.RefusalCount, father = s.FatherBond, heardThree = s.HeardThreeMeaning,
            };
            Save();
        }

        /// <summary>가장 최근에 끝낸 회차. 없으면 null.</summary>
        public static RunSummary LastRun => D.lastRun == null || string.IsNullOrEmpty(D.lastRun.ending) ? null : D.lastRun;

        /// <summary>처음 본 시각. 모르면 null.</summary>
        public static DateTime? EndingSeenAt(string ending)
        {
            int i = D.endings.IndexOf(ending);
            if (i < 0 || i >= D.endingTicks.Count || D.endingTicks[i] <= 0) return null;
            return new DateTime(D.endingTicks[i]);
        }

        // ── 공명어 도감 ─────────────────────────────

        public static int WordCount => D.words.Count;

        public static WordRecord Word(string key) => D.words.Find(w => w.key == key);

        /// <summary>처음 해독한 어휘면 기록하고 true. 이미 있으면 그대로 둔다.</summary>
        public static bool LearnWord(string key, int chapter, string example)
        {
            if (string.IsNullOrEmpty(key) || Word(key) != null) return false;
            D.words.Add(new WordRecord { key = key, chapter = chapter, example = example ?? "", ticks = DateTime.Now.Ticks });
            Save();
            return true;
        }

        // ── 인물 기록 ─────────────────────────────

        /// <summary>만난 인물 열쇠, 만난 순서대로.</summary>
        public static IReadOnlyList<string> People => D.people;

        public static void MeetPerson(string key)
        {
            if (string.IsNullOrEmpty(key) || D.people.Contains(key)) return;
            D.people.Add(key);
            Save();
        }

        // ── 첫 퍼즐 도감 안내 ─────────────────────────────

        public static bool WasCoached(string puzzleId) => D.coached.Contains(puzzleId);

        public static void MarkCoached(string puzzleId)
        {
            if (string.IsNullOrEmpty(puzzleId) || D.coached.Contains(puzzleId)) return;
            D.coached.Add(puzzleId);
            Save();
        }

        public static bool IsEmpty => D.endings.Count == 0 && D.words.Count == 0 && D.people.Count == 0;

        /// <summary>엔딩 기록, 공명어 도감, 인물 기록을 모두 지운다. 세이브까지 지우려면 SaveSystem.DeleteAll도 함께.</summary>
        public static void ResetAll()
        {
            _data = new Data();
            Save();
        }

        /// <summary>개발용: 도감을 비우거나 채운다.</summary>
        public static void OverwriteWords(IEnumerable<WordRecord> words)
        {
            D.words = new List<WordRecord>(words);
            Save();
        }

        /// <summary>개발용: 기록을 지우거나 바꾼 뒤 호출.</summary>
        public static void Overwrite(IEnumerable<string> endings)
        {
            var words = D.words;
            _data = new Data { endings = new List<string>(endings), words = words, people = D.people, coached = D.coached, endlessBest = D.endlessBest };
            foreach (var _ in _data.endings) _data.endingTicks.Add(DateTime.Now.Ticks);
            Save();
        }

        static void Save()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(D)); }
            catch (Exception e) { Debug.LogWarning("[MetaProgress] 기록을 저장하지 못했습니다: " + e.Message); }
        }
    }
}

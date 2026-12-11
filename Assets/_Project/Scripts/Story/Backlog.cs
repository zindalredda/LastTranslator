using System.Collections.Generic;

namespace LastTranslator.Story
{
    /// <summary>
    /// 대사 기록. 이번에 화면에 나온 대사·지문과 고른 선택지를 차례로 모은다 (최근 Max줄).
    /// 새로 시작하거나 불러오면 비운다. 저장하지는 않는다.
    /// </summary>
    public static class Backlog
    {
        public const int Max = 300;

        public sealed class Entry
        {
            public string Speaker; // 비면 지문
            public string Text;
            public bool Choice;    // 내가 고른 선택지
        }

        static readonly List<Entry> _entries = new List<Entry>();
        public static IReadOnlyList<Entry> Entries => _entries;

        public static void Clear() => _entries.Clear();

        public static void AddLine(string speaker, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            Push(new Entry { Speaker = speaker, Text = text });
        }

        public static void AddChoice(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            Push(new Entry { Text = text, Choice = true });
        }

        static void Push(Entry e)
        {
            _entries.Add(e);
            if (_entries.Count > Max) _entries.RemoveRange(0, _entries.Count - Max);
        }
    }
}

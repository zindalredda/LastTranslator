using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using LastTranslator.Save;
using UnityEngine;

namespace LastTranslator.Localization
{
    /// <summary>
    /// 언어. 원문은 한국어이고, 영어는 "한국어 원문 → 영어" 표(Assets/_Project/Localization/en.json)로 바꾼다.
    ///   · 대본 줄, 선택지, 화자 이름: StoryRunner가 꺼낼 때 T()로 바꾼다.
    ///   · 화면 글자: LocalizedTexts가 TMP 글자가 바뀔 때마다 줄과 서식 태그 사이 글 조각을 표에서 찾아 바꾼다.
    ///   · 숫자가 끼는 문장: 코드에서 F("본 엔딩 {0} / 5", n)처럼 형식 문장을 키로 쓴다.
    /// 표에 없는 글은 한국어 그대로 나온다. 표는 Tools/Localization/build_table.py가 만든다.
    /// </summary>
    public static class Loc
    {
        static Dictionary<string, string> _en = new Dictionary<string, string>();
        static readonly Regex Tag = new Regex("<[^>]+>");

        public static event Action Changed;

        public static bool English => GameSettings.Get(GameSettings.Key.Language) == 1;

        public static int Count => _en.Count;

        /// <summary>표를 읽는다 (LocalizationHost가 게임 시작 때 부른다).</summary>
        public static void Load(string json)
        {
            var d = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(json))
            {
                var t = JsonUtility.FromJson<Table>(json);
                if (t?.entries != null)
                    foreach (var e in t.entries)
                        if (!string.IsNullOrEmpty(e.ko) && !string.IsNullOrEmpty(e.en)) d[e.ko] = e.en;
            }
            _en = d;
        }

        public static void NotifyChanged() => Changed?.Invoke();

        /// <summary>글 한 덩어리. 표에 없으면 그대로.</summary>
        public static string T(string ko)
        {
            if (!English || string.IsNullOrEmpty(ko)) return ko;
            if (_en.TryGetValue(ko, out var en)) return en;
            string trimmed = ko.Trim();
            if (trimmed.Length != ko.Length && _en.TryGetValue(trimmed, out en)) return en;
            return ko;
        }

        /// <summary>형식 문장. F("슬롯 {0}에 저장했습니다.", slot)</summary>
        public static string F(string koFormat, params object[] args)
        {
            string f = T(koFormat);
            try { return string.Format(f, args); }
            catch (FormatException) { return string.Format(koFormat, args); }
        }

        public static bool Has(string ko) => _en.ContainsKey(ko);

        /// <summary>
        /// 조각을 이어 만든 이름(도감 칸): "[빛]", "자리 · 닫힌 원", "감각 계열 핵", "세기 3".
        /// 통째로 없으면 조각마다 바꿔 다시 잇는다.
        /// </summary>
        public static string Compose(string ko)
        {
            if (!English || string.IsNullOrEmpty(ko)) return ko;
            if (_en.TryGetValue(ko, out var en)) return en;
            if (ko.StartsWith("[") && ko.EndsWith("]") && ko.Length > 2) return "[" + Compose(ko.Substring(1, ko.Length - 2)) + "]";
            if (ko.Contains(" · "))
            {
                var parts = ko.Split(new[] { " · " }, StringSplitOptions.None);
                for (int i = 0; i < parts.Length; i++) parts[i] = Compose(parts[i]);
                return string.Join(" · ", parts);
            }
            if (ko.Contains(" + "))
            {
                var parts = ko.Split(new[] { " + " }, StringSplitOptions.None);
                for (int i = 0; i < parts.Length; i++) parts[i] = Compose(parts[i]);
                return string.Join(" + ", parts);
            }
            if (ko.EndsWith(" 계열 핵")) return T(ko.Substring(0, ko.Length - 5)) + " cores";
            var m = Regex.Match(ko, @"^(.+?) (\d+)$");
            if (m.Success) return T(m.Groups[1].Value) + " " + m.Groups[2].Value;
            if (ko.StartsWith("자리 ")) return T("자리") + " " + Compose(ko.Substring(3));
            return T(ko);
        }

        /// <summary>
        /// 화면 글 전체를 바꾼다: 통째로 있으면 그것을, 아니면 줄마다, 줄 안에서는 서식 태그 사이 조각마다 찾는다.
        /// 바뀐 것이 없으면 같은 문자열을 돌려준다.
        /// </summary>
        public static string Rich(string text)
        {
            if (!English || string.IsNullOrEmpty(text) || !HasHangul(text)) return text;
            if (_en.TryGetValue(text, out var whole)) return whole;
            var lines = text.Split('\n');
            bool changed = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (!HasHangul(line)) continue;
                if (_en.TryGetValue(line, out var l)) { lines[i] = l; changed = true; continue; }
                string lt = line.Trim();
                if (lt.Length != line.Length && _en.TryGetValue(lt, out l)) { lines[i] = line.Replace(lt, l); changed = true; continue; }
                string r = Runs(line);
                if (!ReferenceEquals(r, line)) { lines[i] = r; changed = true; }
            }
            return changed ? string.Join("\n", lines) : text;
        }

        static string Runs(string line)
        {
            var sb = new StringBuilder();
            int pos = 0;
            bool changed = false;
            foreach (Match m in Tag.Matches(line))
            {
                changed |= AppendRun(sb, line.Substring(pos, m.Index - pos));
                sb.Append(m.Value);
                pos = m.Index + m.Length;
            }
            changed |= AppendRun(sb, line.Substring(pos));
            return changed ? sb.ToString() : line;
        }

        static bool AppendRun(StringBuilder sb, string run)
        {
            string t = run.Trim();
            if (t.Length == 0 || !HasHangul(t) || !_en.TryGetValue(t, out var en)) { sb.Append(run); return false; }
            int lead = run.IndexOf(t, StringComparison.Ordinal);
            sb.Append(run, 0, lead).Append(en).Append(run, lead + t.Length, run.Length - lead - t.Length);
            return true;
        }

        public static bool HasHangul(string s)
        {
            foreach (char c in s)
                if (c >= '가' && c <= '힣') return true;
            return false;
        }

        [Serializable] sealed class Entry { public string ko, en; }
        [Serializable] sealed class Table { public Entry[] entries; }
    }
}

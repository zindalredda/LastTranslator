using System.Collections.Generic;
using System.Text;
using TMPro;

namespace LastTranslator.UI
{
    /// <summary>
    /// 버튼 글의 줄바꿈을 사람이 읽기 좋게 미리 넣는다.
    /// 1) 한 줄에 들어가면 그대로 둔다.
    /// 2) 문장 끝(. ? ! … 뒤의 띄어쓰기)에서 끊어 모든 줄이 폭 안에 들어가면 그렇게 끊는다.
    /// 3) 아니면 띄어쓰기에서 끊되, 마지막 줄에 한두 글자만 남지 않게 줄 길이를 고르게 맞춘다.
    /// </summary>
    public static class LineBreaker
    {
        public static string Break(TMP_Text label, string text, float width)
        {
            if (string.IsNullOrEmpty(text) || text.Contains("\n") || width <= 1f) return text;
            float Measure(string s) => label.GetPreferredValues(s, 100000f, 0f).x;
            if (Measure(text) <= width) return text;

            var sentences = Split(text, true);
            if (sentences.Count > 1)
            {
                var lines = Pack(sentences, width, Measure);
                bool fits = true;
                foreach (var l in lines) if (Measure(l) > width) { fits = false; break; }
                if (fits) return string.Join("\n", lines);
            }

            var words = Split(text, false);
            if (words.Count < 2) return text;
            int count = Pack(words, width, Measure).Count;
            // 같은 줄 수를 유지하는 가장 좁은 폭을 찾아 줄 길이를 고르게 한다
            float lo = Measure(text) / count, hi = width;
            for (int i = 0; i < 12; i++)
            {
                float mid = (lo + hi) * 0.5f;
                var trial = Pack(words, mid, Measure);
                bool ok = trial.Count <= count;
                foreach (var l in trial) if (Measure(l) > mid && !l.Contains(" ")) ok = false;
                if (ok) hi = mid; else lo = mid;
            }
            return string.Join("\n", Pack(words, hi, Measure));
        }

        /// <summary>문장 단위(sentences=true) 또는 낱말 단위로 자른다. 자른 조각은 뒤쪽 띄어쓰기를 뺀 상태다.</summary>
        static List<string> Split(string text, bool sentences)
        {
            var parts = new List<string>();
            var sb = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ' && sb.Length > 0 && (!sentences || EndsSentence(sb)))
                {
                    parts.Add(sb.ToString());
                    sb.Clear();
                    continue;
                }
                sb.Append(c);
            }
            if (sb.Length > 0) parts.Add(sb.ToString());
            return parts;
        }

        static bool EndsSentence(StringBuilder sb)
        {
            int i = sb.Length - 1;
            while (i >= 0 && (sb[i] == '"' || sb[i] == '\'' || sb[i] == '」' || sb[i] == ')')) i--;
            return i >= 0 && (sb[i] == '.' || sb[i] == '?' || sb[i] == '!' || sb[i] == '…' || sb[i] == ':');
        }

        static List<string> Pack(List<string> parts, float width, System.Func<string, float> measure)
        {
            var lines = new List<string>();
            string line = null;
            foreach (var p in parts)
            {
                if (line == null) { line = p; continue; }
                string joined = line + " " + p;
                if (measure(joined) <= width) line = joined;
                else { lines.Add(line); line = p; }
            }
            if (line != null) lines.Add(line);
            return lines;
        }
    }
}

using System.Collections.Generic;

namespace LastTranslator.Story
{
    /// <summary>
    /// 인물 소개. 이름표에 처음 나올 때 역할을 붙이고("강도현 · 위원회 대표"),
    /// 만난 순서대로 인물 기록(MetaProgress)에 남긴다.
    /// 열쇠는 speaker 태그에서 " (" 앞부분: "도현 (전화)" → "도현".
    /// 대사 없이 처음 보이는 인물은 Ink에서 # meet: 정우 로 기록한다.
    /// 역할 표시는 게임을 시작하거나 불러온 뒤 인물마다 한 번씩 (불러온 뒤 다시 알려 주는 셈).
    /// </summary>
    public static class People
    {
        public sealed class Person
        {
            public string Key, Name, Role, About;
            /// <summary>초상 그림 id (Art/Characters/portrait_&lt;id&gt;.png). 비면 초상 없음.</summary>
            public string Portrait;
        }

        public static readonly Person[] All =
        {
            new Person { Key = "도현", Portrait = "dohyun", Name = "강도현", Role = "위원회 국장",
                About = "국제 공동 대응 위원회 국장. 해원을 기지로 불렀다. 통역관 출신 외교관으로, 사람을 살리는 거짓말이 있다고 믿는다. 구조물 가까운 해안 도시에 딸 은서가 산다." },
            new Person { Key = "지안", Portrait = "jian", Name = "오지안", Role = "인터페이스 담당",
                About = "기지에서 해원을 처음 맞은 사람. 정우의 접속도 맡았었다. 30분 접속 규칙을 직접 만들었다. 해원에게 자꾸 커피 취향을 묻는다." },
            new Person { Key = "바벨", Portrait = "babel", Name = "바벨", Role = "AI 번역 시스템",
                About = "코러스의 울림을 자동으로 옮기는 기계 번역. 주어를 자주 잃는다." },
            new Person { Key = "간호사", Portrait = "nurse", Name = "간호사", Role = "의료동 7호실",
                About = "의료동 7호실의 환자를 돌본다." },
            new Person { Key = "정우", Portrait = "jungwoo", Name = "서정우", Role = "전임 번역가",
                About = "해원보다 먼저 코러스를 번역하던 사람. '언어는 결국 다 번역할 수 있다'가 입버릇이었다. 가족이 없어 1호 사용자를 자원했다. 지금은 의료동 7호실에서 허공에 푸른 잔상만 그린다." },
            new Person { Key = "아버지", Portrait = "father", Name = "아버지", Role = "해원의 아버지",
                About = "바닷가 요양원에 있다. 등대지기였고, 아내가 떠난 뒤로 말 대신 불빛으로 딸을 불렀다. 딸의 이름은 잊어 가지만 밤마다 창밖 등대 불빛을 센다." },
            new Person { Key = "한 소령", Portrait = "major_han", Name = "한 소령", Role = "군 연락관",
                About = "구조물을 안보 위협으로 보고 함대와 타격을 준비하는 강경파. 한라함에서 다친 승조원 중에 사관학교 동기가 있다. 확실한 답을 원한다." },
            new Person { Key = "함장", Portrait = "captain", Name = "함장", Role = "한라함",
                About = "코러스 쪽으로 다가가는 해군 함정 한라함의 함장." },
            new Person { Key = "에코", Portrait = "echo", Name = "에코", Role = "해원이 붙인 이름",
                About = "코러스 가운데 해원과 이야기하는 쪽. 말을 주고받을수록 조금씩 윤곽이 생긴다. 에코라는 이름은 해원이 속으로 붙였다." },
            new Person { Key = "위원회 의장", Portrait = "chair", Name = "위원회 의장", Role = "회담 진행",
                About = "마지막 회담을 맡은 사람." },
        };

        /// <summary>다른 이름으로 나오지만 같은 인물. 기록만 하고 이름표는 그대로 둔다.</summary>
        static readonly Dictionary<string, string> Alias = new Dictionary<string, string>
        {
            { "군 연락관", "한 소령" },
        };

        static readonly HashSet<string> _shownThisRun = new HashSet<string>();

        /// <summary>새로 시작하거나 불러올 때. 다음 등장부터 역할을 다시 한 번씩 붙인다.</summary>
        public static void ResetRun() => _shownThisRun.Clear();

        public static Person Find(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            foreach (var p in All)
                if (p.Key == key) return p;
            return null;
        }

        static string KeyOf(string speaker)
        {
            int paren = speaker.IndexOf(" (");
            return (paren >= 0 ? speaker.Substring(0, paren) : speaker).Trim();
        }

        /// <summary>이름표 글자. 처음 나온 인물이면 기록하고 역할을 붙인다.</summary>
        public static string Nameplate(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return speaker;
            string key = KeyOf(speaker);
            if (Alias.TryGetValue(key, out var real))
            {
                Meet(real);
                return speaker;
            }
            var person = Find(key);
            if (person == null) return speaker;
            Meet(person.Key);
            if (!_shownThisRun.Add(person.Key)) return speaker;
            string rest = speaker.Substring(speaker.IndexOf(key) + key.Length); // " (전화)"
            return $"{person.Name}{rest}  <size=62%><color=#3FD1C4>{person.Role}</color></size>";
        }

        /// <summary>화자 태그로 초상 id를 찾는다. "도현 (전화)" → dohyun. 해원은 인물 기록에 없지만 초상은 있다.</summary>
        public static string PortraitOf(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return null;
            string key = KeyOf(speaker);
            if (key == "해원") return "haewon";
            if (Alias.TryGetValue(key, out var real)) key = real;
            return Find(key)?.Portrait;
        }

        /// <summary># meet: 태그나 첫 대사. 이미 만났으면 그대로 둔다.</summary>
        public static void Meet(string key)
        {
            if (Alias.TryGetValue(key, out var real)) key = real;
            if (Find(key) != null) MetaProgress.MeetPerson(key);
        }
    }
}

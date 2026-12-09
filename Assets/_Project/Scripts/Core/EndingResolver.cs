using System.Collections.Generic;

namespace LastTranslator.Core
{
    public enum Ending { A, B, C, D, E }

    /// <summary>최종 선택보다 먼저 확인하는 강제 판정.</summary>
    public enum ForcedResult
    {
        None,       // 최종 선택으로
        EndingC,    // 판정 1: refusal_count 3 이상 → 회담 배제
        EndingB,    // 판정 2: 자아 5 이하, jian_named 없음
        JianRescue  // 판정 2: 자아 5 이하, jian_named 있음 → 자아 6으로 회복 후 최종 선택
    }

    /// <summary>
    /// 엔딩 조건표의 규칙을 한곳에 모은 순수 로직. Unity에 의존하지 않아 단위 테스트가 된다.
    /// Ink에서는 외부 함수 forced_ending(), ending_open("A")로 호출한다.
    /// </summary>
    public static class EndingResolver
    {
        public const int EgoAfterRescue = 6;

        public static ForcedResult CheckForced(GameState s)
        {
            if (s.RefusalCount >= 3) return ForcedResult.EndingC;
            if (s.Ego <= 5) return s.JianNamed ? ForcedResult.JianRescue : ForcedResult.EndingB;
            return ForcedResult.None;
        }

        /// <summary>지안이 이름을 불러 자아가 6이 되도록 닻 점수를 맞춘다.</summary>
        public static int AnchorAfterRescue(GameState s) => EgoAfterRescue - 10 + s.Resonance;

        public static bool IsOpen(GameState s, Ending e)
        {
            switch (e)
            {
                case Ending.A: return s.Resonance >= 5 && s.Ego >= 6;
                case Ending.B: return s.Resonance >= 12;
                case Ending.C: return true; // "번역하지 않는다"는 항상 열림
                case Ending.D: return s.DistortionCount >= 2 || s.Trust >= 7;
                case Ending.E: return MeetsTrueEnding(s);
                default: return false;
            }
        }

        /// <summary>엔딩 E의 다섯 조건. 다 채워도 5장 [어울림] 퍼즐을 풀어야 하며, 포기하면 A.</summary>
        public static bool MeetsTrueEnding(GameState s) =>
            s.Resonance >= 8 &&
            s.Ego >= 10 &&
            s.Trust >= 1 &&
            s.DistortionCount <= 1 &&
            s.FatherBond >= 3 && s.HeardThreeMeaning;

        public static List<Ending> OpenEndings(GameState s)
        {
            var list = new List<Ending>();
            foreach (Ending e in new[] { Ending.E, Ending.A, Ending.B, Ending.C, Ending.D })
                if (IsOpen(s, e)) list.Add(e);
            return list;
        }

        // ---- 엔딩 안의 변형 ----

        /// <summary>D-1 충돌(공명도 4 이하) / D-2 소멸(5 이상).</summary>
        public static bool IsDCollision(GameState s) => s.Resonance <= 4;

        /// <summary>E 에필로그에서 코러스가 플레이어가 만든 "외로움" 울림을 씀.</summary>
        public static bool HasLonelyEpilogue(GameState s) => s.LonelyWord;

        /// <summary>A, E에서 정우가 인간의 말로 말하는 장면 추가.</summary>
        public static bool HasJungwooScene(GameState s) => s.JungwooVisits >= 4;
    }
}

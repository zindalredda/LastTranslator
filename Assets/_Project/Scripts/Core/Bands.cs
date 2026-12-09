namespace LastTranslator.Core
{
    public enum GaugeBand { Low, Mid, High }

    /// <summary>자아 구간. 화면 연출(이름표, 일기, 지안 대사)이 이 값으로 바뀐다.</summary>
    public enum EgoBand { Danger, Shaky, Stable }

    /// <summary>엔딩 조건표 "판정 구간" 표 그대로.</summary>
    public static class Bands
    {
        // 공명도: 4 이하 / 5~11 / 12 이상
        public static GaugeBand Resonance(int v) =>
            v <= 4 ? GaugeBand.Low : v <= 11 ? GaugeBand.Mid : GaugeBand.High;

        // 인류의 신뢰: 0 이하 / 1~6 / 7 이상
        public static GaugeBand Trust(int v) =>
            v <= 0 ? GaugeBand.Low : v <= 6 ? GaugeBand.Mid : GaugeBand.High;

        // 자아: 5 이하 위험 / 6~12 흔들림 / 13 이상 안정
        public static EgoBand Ego(int v) =>
            v <= 5 ? EgoBand.Danger : v <= 12 ? EgoBand.Shaky : EgoBand.Stable;
    }
}

namespace LastTranslator.Core
{
    /// <summary>
    /// 엔딩 판정과 UI에 필요한 값의 스냅숏.
    /// 실제 값의 원본은 Ink 변수이고, InkVariableBridge가 이 객체를 채운다.
    /// 변수 이름은 설정 바이블의 플래그 이름과 같다.
    /// </summary>
    public sealed class GameState
    {
        // 게이지 (모두 0에서 시작)
        public int Resonance;        // resonance  : 공명도
        public int Trust;            // trust      : 인류의 신뢰
        public int Anchor;           // anchor     : 닻 점수

        // 보조 플래그 (엔딩 조건표)
        public int DistortionCount;  // distortion_count (최대 3)
        public int RefusalCount;     // refusal_count    (최대 3)
        public int FatherBond;       // father_bond      (최대 4)
        public int JungwooVisits;    // jungwoo_visits
        public bool HeardThreeMeaning; // heard_three_meaning
        public bool LonelyWord;      // lonely_word
        public bool JianNamed;       // jian_named

        /// <summary>자아 = 10 + 닻 − 공명도. 화면에는 숫자로 나오지 않는다.</summary>
        public int Ego => System.Math.Max(0, System.Math.Min(20, 10 + Anchor - Resonance)); // 자아 0~20 (globals.ink ego()와 같게)

        public EgoBand EgoBand => Bands.Ego(Ego);
        public GaugeBand ResonanceBand => Bands.Resonance(Resonance);
        public GaugeBand TrustBand => Bands.Trust(Trust);

        public GameState Clone() => (GameState)MemberwiseClone();
    }
}

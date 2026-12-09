namespace LastTranslator.Core.Glyphs
{
    /// <summary>① 핵: 기본 어휘 24개. 순서는 설정 바이블 표 순서.</summary>
    public enum CoreGlyph
    {
        // 존재
        Exist,      // [있음]
        End,        // [끝남]
        Arise,      // [생겨남]
        Scatter,    // [흩어짐]
        Gather,     // [모임]
        // 감각 (이후 계열 구분은 바이블 "계열별 공통 형태" 표 참고)
        Light,      // [빛]
        Sound,      // [소리]
        Echo,       // [울림]
        Silence,    // [고요]  (부정에도 쓰임)
        Touch,      // [닿음]
        Water,      // [물]
        Motion,     // [움직임]
        Fill,       // [채움]
        Guard,      // [지킴]
        Break,      // [부숨]
        Tremble,    // [떨림]
        Warmth,     // [따뜻함]
        Cold,       // [차가움]
        Fear,       // [두려움]
        Know,       // [앎]
        Same,       // [같음]
        Different,  // [다름]
        Give,       // [줌]
        Seek,       // [구함]
    }

    /// <summary>② 자리 (필수). 대명사 대신 위치만 표시한다.</summary>
    public enum Place
    {
        Here,   // 여기 : 닫힌 원      → 나, 우리
        Near,   // 곁   : 위쪽이 열린 원 → 너, 당신
        There,  // 저기 : 점선 원      → 그, 그들
        All,    // 모두 : 테두리 없음   → 모든 존재
    }

    /// <summary>③ 흐름 (선택). 방향이자 시간.</summary>
    public enum Flow
    {
        None,     // 시간과 무관한 진실
        Approach, // 다가옴 : 곧 일어날 일
        Stay,     // 머무름 : 지금
        Spread,   // 퍼짐   : 앞으로 계속됨
        Return,   // 돌아옴 : 기억, 이미 일어난 일
    }

    /// <summary>⑤ 결 (선택). 말하는 태도. 색과 떨림으로 표현.</summary>
    public enum Tone
    {
        None,
        Clear,  // 맑음 : 흰색 #FFFFFF, 떨림 없음 → 확실함
        Cloudy, // 흐림 : 회색 #9AA3AD, 느린 떨림 → 추측
        Wish,   // 바람 : 푸른색 #6FA8FF, 부드러운 떨림 → 소망
        Open,   // 열림 : 금색 #E8C15A, 끝이 끊긴 떨림 → 물음
        Pain,   // 아픔 : 붉은색 #E0564B, 날카로운 떨림 → 고통
    }
}

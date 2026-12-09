// ─────────────────────────────────────────────
// 게이지와 엔딩 관련 플래그. 이름은 설정 바이블과 같게 유지한다.
// C#(InkVariableBridge)이 이 변수들을 지켜본다.
// ─────────────────────────────────────────────

// 게이지 (모두 0에서 시작)
VAR resonance = 0        // 공명도
VAR trust = 0            // 인류의 신뢰
VAR anchor = 0           // 닻 점수
// 게이지 범위 (시나리오 정리 1-3). 더하고 뺄 때는 add_capped를 쓴다:
//   ~ add_capped(resonance, 1, RESONANCE_MAX)   ~ add_capped(trust, -2, TRUST_MAX)
CONST RESONANCE_MAX = 15 // 공명도 0~15
CONST ANCHOR_MAX = 12    // 닻 0~12
CONST TRUST_MAX = 10     // 신뢰 0~10
CONST EGO_MAX = 20       // 자아 0~20 (계산값을 이 안으로 자른다)

// 엔딩 조건표의 보조 플래그
VAR distortion_count = 0 // 최대 3
VAR refusal_count = 0    // 최대 3, babel_spoke 포함
VAR father_bond = 0      // 최대 4
VAR jungwoo_visits = 0
VAR saw_three_flashes = false
VAR heard_three_meaning = false
VAR lonely_word = false
VAR jian_named = false

// 지금 몇 장인지 (세이브 슬롯 표시용). 각 장 첫 knot에서 바꾼다.
VAR chapter = 1

// 세이브 슬롯 이름 (엔딩 뒤). 비어 있으면 자아에 따라 "해원" / "여기".
VAR save_name = ""

// 퍼즐 결과 (C#이 써 넣음)
VAR puzzle_result = ""

// 이름 입력 결과 (C#이 써 넣음. # input: 태그 참고)
VAR input_text = ""

// 장별 플래그는 각 장 파일 위쪽에 VAR로 추가한다.

// 자아 = 10 + 닻 − 공명도
=== function ego()
    ~ return MAX(0, MIN(EGO_MAX, 10 + anchor - resonance))

// 0~max 범위를 지키며 더하기 (빼기는 amount에 음수)
=== function add_capped(ref x, amount, max)
    ~ x = x + amount
    { x > max:
        ~ x = max
    }
    { x < 0:
        ~ x = 0
    }


// C# 외부 함수 (StoryRunner에서 연결).
// Inky에서 혼자 테스트할 때는 아래 대체 구현이 쓰인다.
EXTERNAL forced_ending()
EXTERNAL ending_open(id)
EXTERNAL in_game()
EXTERNAL replay()
EXTERNAL seen_ending(id)

// 다회차 힌트용. 게임에서는 C#이 회차 기록(엔딩을 봤는지)을 돌려준다.
// Inky에서 다회차 대사를 보려면 아래 값을 true로 바꾼다 (모든 엔딩을 본 것으로 취급).
VAR inky_replay = false
=== function replay()
    ~ return inky_replay
=== function seen_ending(id)
    ~ return inky_replay

// 게임에서는 C#이 true를 돌려준다. Inky에서는 false라서
// 퍼즐 대신 결과를 직접 고르는 테스트용 선택지가 나온다.
=== function in_game()
    ~ return false

=== function forced_ending()
    { refusal_count >= 3:
        ~ return "C"
    }
    { ego() <= 5:
        { jian_named:
            ~ return "JIAN"
        - else:
            ~ return "B"
        }
    }
    ~ return ""

=== function ending_open(id)
    { id:
    - "A":
        ~ return resonance >= 5 && ego() >= 6
    - "B":
        ~ return resonance >= 12
    - "C":
        ~ return true
    - "D":
        ~ return distortion_count >= 2 || trust >= 7
    - "E":
        ~ return resonance >= 8 && ego() >= 10 && trust >= 1 && distortion_count <= 1 && father_bond >= 3 && heard_three_meaning
    - else:
        ~ return false
    }
